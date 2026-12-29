using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>Finds which blocks of the world belong to a building, whatever its shape.</summary>
public class BuildingBlocks(IBlockSpace blocks)
{
    /// <summary>
    /// How far from the room to look, in blocks. The limit keeps a long fence or a town wall
    /// from being followed to its end.
    /// </summary>
    private const int MaxDistance = 16;

    /// <summary>Blocks that belong to the town, even if they touch a building.</summary>
    private static readonly StringName[] TownBlocks = [Rails.MinecartKey, .. RoadKind.All.Select(kind => kind.BlockKey)];

    /// <summary>The box that contains every block that can belong to the building.</summary>
    public static BlockBox GetRange(Building building) => Widen(BlockBox.Around(building.Room.Shell));

    /// <summary>The box that contains the special block of any building that this block can belong to.</summary>
    public static BlockBox GetRange(Vector3I block) => Widen(Widen(new BlockBox(block, block)));

    /// <summary>The blocks of the room itself: its walls, floor, ceiling and furniture.</summary>
    public IReadOnlySet<Vector3I> FindRoom(Building building) =>
        building.Room.Cells.Concat(building.Room.Shell).Where(cell => !IsEmpty(cell) && !IsLandscape(cell)).ToHashSet();

    /// <summary>
    /// The blocks of the room and all the placed blocks connected to it, such as other rooms, a roof or a porch.
    /// </summary>
    /// <param name="others">Other buildings, whose rooms are left out.</param>
    public IReadOnlySet<Vector3I> FindConnected(Building building, IEnumerable<Building> others)
    {
        BlockBox range = GetRange(building);
        HashSet<Vector3I> ofOthers = others
            .SelectMany(other => other.Room.Cells.Concat(other.Room.Shell))
            .ToHashSet();
        return Spread(FindRoom(building), cell => range.Contains(cell) && !ofOthers.Contains(cell)).ToHashSet();
    }

    /// <summary>
    /// The building nearest to this block, among those connected to it by placed blocks. Null if there is none.
    /// </summary>
    public Building? FindBuildingOf(Vector3I block, IEnumerable<Building> nearby)
    {
        BlockBox range = Widen(new BlockBox(block, block));
        Dictionary<Vector3I, Building> buildings = [];
        foreach (Building building in nearby)
        {
            foreach (Vector3I cell in building.Room.Shell)
            {
                buildings.TryAdd(cell, building);
            }
        }
        return Spread([block], range.Contains).Select(buildings.GetValueOrDefault).FirstOrDefault(building => building != null);
    }

    /// <summary>
    /// Goes from each block to the placed blocks that touch it, and returns them all, the closest to the start first.
    /// </summary>
    private IEnumerable<Vector3I> Spread(IEnumerable<Vector3I> start, Func<Vector3I, bool> isInside)
    {
        HashSet<Vector3I> found = [.. start];
        Queue<Vector3I> toVisit = new(found);
        while (toVisit.TryDequeue(out Vector3I cell))
        {
            yield return cell;
            // Diagonal neighbors count too, because the blocks of a sloping roof only touch at their edges.
            foreach (Vector3I neighbor in new BlockBox(cell - Vector3I.One, cell + Vector3I.One).Cells)
            {
                if (isInside(neighbor) && IsPlaced(neighbor) && found.Add(neighbor))
                {
                    toVisit.Enqueue(neighbor);
                }
            }
        }
    }

    /// <summary>Whether the cell contains water, or ground or trees made by the terrain generator.</summary>
    public bool IsLandscape(Vector3I cell)
    {
        BlockType type = GetType(cell);
        return type.Shape == BlockShape.Liquid || (!blocks.IsEdited(cell) && (type.Ground != GroundKind.None || type.IsTreePart));
    }

    /// <summary>
    /// Whether the cell contains nothing that belongs to a building. Plants and crops count as empty,
    /// because they grow by themselves, and so does scaffolding, which is only there for a while.
    /// </summary>
    private bool IsEmpty(Vector3I cell) => GetType(cell) is var type && (type.Id == BlockId.Air || type.Shape == BlockShape.Cross || type.GrowSeconds > 0.0 || type.IsClimbable);

    private static BlockBox Widen(BlockBox box) => new(box.First - MaxDistance * Vector3I.One, box.Last + MaxDistance * Vector3I.One);

    /// <summary>
    /// Whether someone placed a block there that can belong to a building. Ground doesn't count,
    /// because people use it to fill holes.
    /// </summary>
    private bool IsPlaced(Vector3I cell) =>
        blocks.IsEdited(cell) && !IsEmpty(cell) && !IsLandscape(cell) && GetType(cell).Ground == GroundKind.None && !TownBlocks.Contains(GetType(cell).Key);

    private BlockType GetType(Vector3I cell) => BlockRegistry.GetType(blocks.GetBlock(cell));
}
