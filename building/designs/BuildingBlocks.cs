using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>Tells which blocks of the world are part of a building, whatever its shape.</summary>
public class BuildingBlocks(IBlockSpace blocks)
{
    /// <summary>In blocks around the room: a long fence or a town wall isn't followed to its end.</summary>
    private const int MaxDistance = 16;

    /// <summary>They serve the town, not the building they touch.</summary>
    private static readonly StringName[] TownBlocks = [Town.FlagKey, Rails.MinecartKey, .. RoadKind.All.Select(kind => kind.BlockKey)];

    /// <summary>How far its blocks can be.</summary>
    public static BlockBox GetRange(Building building) => Widen(BlockBox.Around(building.Room.Shell));

    /// <summary>Where the special block can be of a building that this block is part of.</summary>
    public static BlockBox GetRange(Vector3I block) => Widen(Widen(new BlockBox(block, block)));

    /// <summary>The room only: its walls, floor, ceiling and furniture.</summary>
    public IReadOnlySet<Vector3I> FindRoom(Building building) =>
        building.Room.Cells.Concat(building.Room.Shell).Where(cell => !IsEmpty(cell) && !IsLandscape(cell)).ToHashSet();

    /// <summary>The room, and every block that somebody placed and that touches it, directly or not: other rooms, a roof, a porch.</summary>
    /// <param name="others">Buildings to stop at.</param>
    public IReadOnlySet<Vector3I> FindConnected(Building building, IEnumerable<Building> others)
    {
        BlockBox range = GetRange(building);
        HashSet<Vector3I> ofOthers = others
            .Where(other => !building.Room.Cells.Contains(other.Position))
            .SelectMany(other => other.Room.Cells.Concat(other.Room.Shell))
            .ToHashSet();
        return Spread(FindRoom(building), cell => range.Contains(cell) && !ofOthers.Contains(cell)).ToHashSet();
    }

    /// <summary>The closest building that this block touches, directly or not. Null if there's none.</summary>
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

    /// <summary>From block to block that somebody placed, closest first.</summary>
    private IEnumerable<Vector3I> Spread(IEnumerable<Vector3I> start, Func<Vector3I, bool> isInside)
    {
        HashSet<Vector3I> found = [.. start];
        Queue<Vector3I> toVisit = new(found);
        while (toVisit.TryDequeue(out Vector3I cell))
        {
            yield return cell;
            // Diagonals too, for the steps of a sloping roof.
            foreach (Vector3I neighbor in new BlockBox(cell - Vector3I.One, cell + Vector3I.One).Cells)
            {
                if (isInside(neighbor) && IsPlaced(neighbor) && found.Add(neighbor))
                {
                    toVisit.Enqueue(neighbor);
                }
            }
        }
    }

    /// <summary>Ground and trees that were there before, and water.</summary>
    public bool IsLandscape(Vector3I cell)
    {
        BlockType type = GetType(cell);
        return type.Shape == BlockShape.Liquid || (!blocks.IsEdited(cell) && (type.Ground != GroundKind.None || type.IsTreePart));
    }

    /// <summary>Plants and crops grow by themselves: they aren't part of a building.</summary>
    public bool IsEmpty(Vector3I cell) => GetType(cell) is var type && (type.Id == BlockId.Air || type.Shape == BlockShape.Cross || type.GrowSeconds > 0.0);

    private static BlockBox Widen(BlockBox box) => new(box.First - MaxDistance * Vector3I.One, box.Last + MaxDistance * Vector3I.One);

    /// <summary>Ground doesn't count: people fill holes with it.</summary>
    private bool IsPlaced(Vector3I cell) =>
        blocks.IsEdited(cell) && !IsEmpty(cell) && !IsLandscape(cell) && GetType(cell).Ground == GroundKind.None && !TownBlocks.Contains(GetType(cell).Key);

    private BlockType GetType(Vector3I cell) => BlockRegistry.GetType(blocks.GetBlock(cell));
}
