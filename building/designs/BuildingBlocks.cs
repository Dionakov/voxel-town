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

    public static BlockBox GetRange(Building building)
    {
        BlockBox box = BlockBox.Around(building.Room.Shell);
        return new BlockBox(box.First - MaxDistance * Vector3I.One, box.Last + MaxDistance * Vector3I.One);
    }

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
        HashSet<Vector3I> found = [.. FindRoom(building)];
        Queue<Vector3I> toVisit = new(found);
        while (toVisit.TryDequeue(out Vector3I cell))
        {
            // Diagonals too, for the steps of a sloping roof.
            foreach (Vector3I neighbor in new BlockBox(cell - Vector3I.One, cell + Vector3I.One).Cells)
            {
                if (range.Contains(neighbor) && !ofOthers.Contains(neighbor) && IsPlaced(neighbor) && found.Add(neighbor))
                {
                    toVisit.Enqueue(neighbor);
                }
            }
        }
        return found;
    }

    /// <summary>Ground and trees that were there before, and water.</summary>
    public bool IsLandscape(Vector3I cell)
    {
        BlockType type = GetType(cell);
        return type.Shape == BlockShape.Liquid || (!blocks.IsEdited(cell) && (type.Ground != GroundKind.None || type.IsTreePart));
    }

    /// <summary>Plants and crops grow by themselves: they aren't part of a building.</summary>
    public bool IsEmpty(Vector3I cell) => GetType(cell) is var type && (type.Id == BlockId.Air || type.Shape == BlockShape.Cross || type.GrowSeconds > 0.0);

    /// <summary>Ground doesn't count: people fill holes with it.</summary>
    private bool IsPlaced(Vector3I cell) =>
        blocks.IsEdited(cell) && !IsEmpty(cell) && !IsLandscape(cell) && GetType(cell).Ground == GroundKind.None && !TownBlocks.Contains(GetType(cell).Key);

    private BlockType GetType(Vector3I cell) => BlockRegistry.GetType(blocks.GetBlock(cell));
}
