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
    private const int WallHeight = 3;

    public int MinHeight => kind == ShapeKind.Floor ? 0 : 1;
    public int MaxHeight => 16;
    /// <summary>A floor replaces the ground, and a roof lies on walls of the usual height.</summary>
    public int StartHeight => kind switch { ShapeKind.Floor => 0, ShapeKind.Walls => WallHeight, _ => WallHeight + 1 };
    public string? Problem => FindMaterial() == null ? "Hold the block to build with, such as planks" : null;

    /// <summary>
    /// For walls, the height is the number of layers. For a floor or a roof, it is how far above the first corner they start.
    /// </summary>
    public BlockBox MakeBox(Vector3I first, Vector3I second, int height)
    {
        BlockBox layer = IZonePlan.MakeBox(first, second, first.Y + height, first.Y + height);
        return kind switch
        {
            ShapeKind.Walls => layer with { First = layer.First with { Y = first.Y + 1 } },
            ShapeKind.Roof => layer with { Last = layer.Last + (CountRoofLayers(layer) - 1) * Vector3I.Up },
            _ => layer,
        };
    }

    public ConstructionSite? Plan(BlockBox box)
    {
        if (FindMaterial() is not BlockType material)
            return null;
        Dictionary<Vector3I, BlockType> wanted = ListCells(box)
            .Where(entry => IsOpen(entry.Cell))
            .ToDictionary(entry => entry.Cell - box.First, entry => FacingRules.Face(material, entry.Inward));
        ConstructionSite site = new(box.First, new BuildingDesign(kind.ToString(), ShapeKey, box.Size, 0, wanted));
        return site.IsFinished(blocks.GetBlock) ? null : site;
    }

    public string Describe(BlockBox box, int height)
    {
        string size = $"{box.Size.X} x {box.Size.Z} blocks";
        string place = kind == ShapeKind.Walls ? $"{box.Size.Y} high" : height == 0 ? "in the ground" : $"{height} above the ground";
        return $"{kind} of {FindMaterial()?.Name.ToLower()}, {size}, {place}";
    }

    /// <summary>Only blocks that are a wall by themselves. The others are furniture, ground, or two blocks large.</summary>
    private BlockType? FindMaterial() =>
        getMaterial() is BlockType { IsFixture: false, Ground: GroundKind.None } type && type.OtherHalf.IsEmpty && Room.IsWall(type) ? type : null;

    /// <summary>The cells of the shape, each with the direction toward the inside.</summary>
    private IEnumerable<(Vector3I Cell, Vector3I Inward)> ListCells(BlockBox box) => kind switch
    {
        ShapeKind.Walls => ListRing(box),
        ShapeKind.Roof => Enumerable.Range(0, box.Size.Y).SelectMany(layer => ListRing(GetRoofLayer(box, layer))),
        _ => box.Cells.Select(cell => (cell, Vector3I.Forward)),
    };

    private static int CountRoofLayers(BlockBox layer) => (Math.Min(layer.Size.X, layer.Size.Z) + 1) / 2;

    private static BlockBox GetRoofLayer(BlockBox box, int layer)
    {
        Vector3I inset = layer * new Vector3I(1, 0, 1);
        return new BlockBox((box.First + inset) with { Y = box.First.Y + layer }, (box.Last - inset) with { Y = box.First.Y + layer });
    }

    /// <summary>The cells on the four sides of a box, without its top and bottom.</summary>
    private static IEnumerable<(Vector3I Cell, Vector3I Inward)> ListRing(BlockBox box)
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
