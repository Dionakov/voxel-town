using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>
/// Plans walls, a floor or a roof made of one kind of block. What people built already stays as it is, for example a door that
/// the player put down first.
/// </summary>
/// <param name="getMaterial">Returns the block to build with. Null if the player holds none.</param>
public class ShapePlan(ShapeKind kind, IBlockSpace blocks, ConstructionSites sites, Func<BlockType?> getMaterial) : IZonePlan
{
    /// <summary>The value of SpecialBlock in the design of a shape.</summary>
    private static readonly StringName ShapeKey = "shape";
    /// <summary>What closes the ends of a tent-shaped roof made of slopes. Slopes would leave holes there.</summary>
    private static readonly StringName RoofEndKey = "planks";
    private const int WallHeight = 3;
    private const int MaxWallHeight = 16;

    private RoofStyle _roofStyle;

    public int MinHeight => kind switch { ShapeKind.Floor => 0, ShapeKind.Walls => 1, _ => 1 - IZonePlan.MaxLength / 2 };
    public int MaxHeight => kind == ShapeKind.Roof ? 0 : MaxWallHeight;
    /// <summary>A floor replaces the ground, and a roof has all its levels.</summary>
    public int StartHeight => kind == ShapeKind.Walls ? WallHeight : 0;
    public string HeightHint => kind == ShapeKind.Roof ? "steeper or flatter" : "higher or lower";
    public string TurnHint => kind == ShapeKind.Roof ? "another shape" : "";
    public string? Problem => FindMaterial() == null ? "Hold the block to build with, such as planks" : null;

    public void Turn() => _roofStyle = (RoofStyle)(((int)_roofStyle + 1) % Enum.GetValues<RoofStyle>().Length);

    /// <summary>
    /// For walls, the height is the number of layers. For a floor, it is how far above the first corner it lies. For a roof, it
    /// is 0 for all the levels, or less to leave out the top ones.
    /// </summary>
    public BlockBox MakeBox(Vector3I first, Vector3I second, int height) => kind switch
    {
        ShapeKind.Walls => IZonePlan.MakeBox(first, second, first.Y + 1, first.Y + height),
        ShapeKind.Roof => MakeRoofBox(IZonePlan.MakeBox(first, second, first.Y, first.Y), height),
        _ => IZonePlan.MakeBox(first, second, first.Y + height, first.Y + height),
    };

    private BlockBox MakeRoofBox(BlockBox layer, int height)
    {
        int bottom = FindRoofBase(layer).FindBottom(layer, MaxWallHeight + 1) ?? layer.First.Y + WallHeight + 1;
        BlockBox lowest = new(layer.First with { Y = bottom }, layer.Last with { Y = bottom });
        int levels = Math.Max(MakeRoof(lowest).MaxLevels + height, 1);
        return lowest with { Last = lowest.Last + (levels - 1) * Vector3I.Up };
    }

    private RoofShape MakeRoof(BlockBox box) => new(FindRoofBase(box).FindArea(box), _roofStyle);

    /// <summary>The walls under a roof can be built already or only planned.</summary>
    private RoofBase FindRoofBase(BlockBox box)
    {
        HashSet<Vector3I> planned = sites.All
            .SelectMany(site => site.Cells)
            .Where(entry => Room.IsWall(entry.Value) && box.Contains(entry.Key with { Y = box.First.Y }))
            .Select(entry => entry.Key)
            .ToHashSet();
        return new RoofBase(cell => planned.Contains(cell) || IsBuiltWall(cell));
    }

    private bool IsBuiltWall(Vector3I cell) =>
        BlockRegistry.GetType(blocks.GetBlock(cell)) is { Ground: GroundKind.None, IsTreePart: false } type && Room.IsWall(type) && blocks.IsEdited(cell);

    public ConstructionSite? Plan(BlockBox box)
    {
        if (FindMaterial() is not BlockType material)
            return null;
        Dictionary<Vector3I, BlockType> wanted = ListCells(box)
            .Where(entry => IsOpen(entry.Cell))
            .ToDictionary(entry => entry.Cell - box.First, entry => MakeBlock(material, entry.Uphill));
        ConstructionSite site = new(box.First, new BuildingDesign(kind.ToString(), ShapeKey, box.Size, 0, wanted));
        return site.IsFinished(blocks.GetBlock) ? null : site;
    }

    private static BlockType MakeBlock(BlockType material, Vector3I? uphill)
    {
        if (uphill is Vector3I direction)
            return FacingRules.Face(material, direction);
        return material.Facing == Facing.Uphill ? BlockRegistry.GetByKey(RoofEndKey) : material;
    }

    public string Describe(BlockBox box, int height)
    {
        string size = $"{box.Size.X} x {box.Size.Z} blocks";
        string place = kind switch
        {
            ShapeKind.Walls => $"{box.Size.Y} high",
            ShapeKind.Roof => $"{Widgets.Count(box.Size.Y, "level")}, {(_roofStyle == RoofStyle.AllSides ? "rising from all sides" : "tent-shaped")}",
            _ => height == 0 ? "in the ground" : $"{height} above the ground",
        };
        return $"{kind} of {FindMaterial()?.Name.ToLower()}, {size}, {place}";
    }

    /// <summary>Only blocks that are a wall by themselves. The others are furniture, ground, or two blocks large.</summary>
    private BlockType? FindMaterial() =>
        getMaterial() is BlockType { IsFixture: false, Ground: GroundKind.None } type && type.OtherHalf.IsEmpty && Room.IsWall(type) ? type : null;

    /// <summary>The cells of the shape, each with the direction in which a slope rises there. Null where no slope fits.</summary>
    private IEnumerable<(Vector3I Cell, Vector3I? Uphill)> ListCells(BlockBox box) => kind switch
    {
        ShapeKind.Walls => ListRing(box),
        ShapeKind.Roof => MakeRoof(box).ListBlocks(box.Size.Y).Select(block => (block.Cell + box.First.Y * Vector3I.Up, block.Uphill)),
        _ => box.Cells.Select(cell => (cell, (Vector3I?)Vector3I.Forward)),
    };

    /// <summary>The cells on the four sides of a box, without its top and bottom, each with the direction toward the inside.</summary>
    private static IEnumerable<(Vector3I Cell, Vector3I? Uphill)> ListRing(BlockBox box)
    {
        foreach (Vector3I cell in box.Cells)
        {
            // A wall one block wide has no inside, so its blocks all face the same way.
            if (box.Size.X > 1 && (cell.Z == box.First.Z || cell.Z == box.Last.Z))
                yield return (cell, cell.Z == box.First.Z ? Vector3I.Back : Vector3I.Forward);
            else if (cell.X == box.First.X || cell.X == box.Last.X)
                yield return (cell, cell.X == box.First.X ? Vector3I.Right : Vector3I.Left);
        }
    }

    /// <summary>Whether builders may put a block there: nothing that people built, no ore, no water and no other plan.</summary>
    private bool IsOpen(Vector3I cell)
    {
        BlockType type = BlockRegistry.GetType(blocks.GetBlock(cell));
        bool isNatural = type.Id == BlockId.Air || type.Ground != GroundKind.None || type.IsTreePart || BlockRegistry.IsPlant(type.Id) || !blocks.IsEdited(cell);
        return isNatural && !type.IsFixture && type.Shape != BlockShape.Liquid && !BlockRegistry.IsNodePart(type.Id) && sites.All.All(site => site.Find(cell) == null);
    }
}
