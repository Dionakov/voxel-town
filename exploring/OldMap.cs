using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>Leads the player from one old chest to the next.</summary>
/// <param name="listRuins">Returns the ruins around a position, nearest first.</param>
public class OldMap(Func<Vector3I, IEnumerable<LandmarkPlan>> listRuins, IBlockSpace blocks)
{
    /// <summary>
    /// The chest that the map leads to now. Null before the player finds a first map, and when no
    /// unopened chest is left nearby.
    /// </summary>
    public MapMark? Mark { get; private set; }

    /// <summary>
    /// Marks the nearest chest that hasn't been opened. Call it after the chest at openedChest has been emptied.
    /// </summary>
    public void FindNext(Vector3I openedChest) => Mark = listRuins(openedChest)
        .Where(ruin => ruin.OldChest is Vector3I chest && !IsOpened(chest))
        .Select(ruin => new MapMark(ruin.Landmark.Name, ruin.OldChest!.Value))
        .FirstOrDefault();

    /// <summary>
    /// Whether the player already opened that chest. Opening it is the only way to change its block, so an edited
    /// block means that it was opened.
    /// </summary>
    private bool IsOpened(Vector3I chest) => blocks.IsEdited(chest);

    public void Restore(MapMark mark) => Mark = mark;
}
