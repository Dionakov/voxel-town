using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>Leads the player from one old chest to the next.</summary>
/// <param name="listRuins">What people built around a place, the nearest first.</param>
public class OldMap(Func<Vector3I, IEnumerable<LandmarkPlan>> listRuins, IBlockSpace blocks)
{
    /// <summary>Null until the player finds a first map, and when there's nothing left around.</summary>
    public MapMark? Mark { get; private set; }

    /// <summary>Call once the chest there is empty.</summary>
    public void FindNext(Vector3I openedChest) => Mark = listRuins(openedChest)
        .Where(ruin => ruin.OldChest is Vector3I chest && !IsOpened(chest))
        .Select(ruin => new MapMark(ruin.Landmark.Name, ruin.OldChest!.Value))
        .FirstOrDefault();

    /// <summary>The player can't change an old chest in another way.</summary>
    private bool IsOpened(Vector3I chest) => blocks.IsEdited(chest);

    public void Restore(MapMark mark) => Mark = mark;
}
