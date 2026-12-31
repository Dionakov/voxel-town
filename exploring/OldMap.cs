using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>Leads the player to an old chest far away, with much more inside than the others.</summary>
/// <param name="listRuins">Returns the ruins around a position, the most interesting first. The map leads to the first one with an unopened chest.</param>
public class OldMap(Func<Vector3I, IEnumerable<LandmarkPlan>> listRuins, IBlockSpace blocks)
{
    /// <summary>The shortest way that a map leads, in blocks. The nearer chests are easy to find without a map.</summary>
    public const int MinDistance = 300;

    /// <summary>The chest that the map leads to. Null if the player has no map.</summary>
    public MapMark? Mark { get; private set; }

    /// <summary>Marks the first unopened chest that is far enough. Marks none if there isn't any.</summary>
    /// <param name="from">Where the player finds the map.</param>
    public void MarkFarChest(Vector3I from) => Mark = listRuins(from)
        .Where(ruin => ruin.OldChest is Vector3I chest && !IsOpened(chest) && chest.DistanceTo(from) >= MinDistance)
        .Select(ruin => new MapMark(ruin.Landmark.Name, ruin.OldChest!.Value))
        .FirstOrDefault();

    /// <summary>
    /// Whether the player already opened that chest. Opening it is the only way to change its block, so an edited
    /// block means that it was opened.
    /// </summary>
    private bool IsOpened(Vector3I chest) => blocks.IsEdited(chest);

    /// <summary>Throws the map away, once the player found the chest.</summary>
    public void Clear() => Mark = null;

    public void Restore(MapMark mark) => Mark = mark;
}
