using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>Collects the state of every system and writes it to the save of the world.</summary>
public class GameSaver(WorldSave save, World world, Player player, FirstPersonCamera camera, TimeOfDay timeOfDay, Growth growth, Towns towns, Progression progression, DesignBook designs, OldMap oldMap)
{
    /// <summary>Values that change when there is something new to save.</summary>
    private readonly record struct Progress(WorldEdits Edits, int InventoryRevision, int VillagersRevision, Vector3 PlayerPosition);

    private const float MinBlocksMoved = 1.0f;

    private Progress? _saved;

    /// <summary>False if a save exists but couldn't be read, so that a new world never overwrites it.</summary>
    public bool IsEnabled { get; init; } = true;

    /// <summary>Restores everything except the world and the towns, which are restored when they start.</summary>
    public void Restore(WorldState state)
    {
        if (state.Player != null)
        {
            player.Restore(state.Player);
        }
        if (state.Camera != null)
        {
            camera.Restore(state.Camera);
        }
        if (state.Time != null)
        {
            timeOfDay.Restore(state.Time);
        }
        if (state.Inventory != null)
        {
            player.Inventory.Restore(state.Inventory);
        }
        if (state.Villagers != null)
        {
            towns.First.Villagers.Restore(state.Villagers);
        }
        if (state.Growth != null)
        {
            growth.Restore(state.Growth);
        }
        if (state.Progression != null)
        {
            progression.Restore(state.Progression);
        }
        if (state.Designs != null)
        {
            designs.Restore(state.Designs);
        }
        if (state.OldMap != null)
        {
            oldMap.Restore(state.OldMap);
        }
        _saved = GetProgress(state.Edits);
    }

    /// <summary>Returns false if nothing was saved.</summary>
    public bool Save()
    {
        if (!IsEnabled)
        {
            GD.PushWarning($"Saving disabled: {save.GetFolder()} couldn't be loaded");
            return false;
        }
        if (!save.Write(GetState()))
            return false;
        _saved = GetProgress(world.Edits);
        return true;
    }

    public void SaveIfChanged()
    {
        if (HasChanged())
        {
            Save();
        }
    }

    private WorldState GetState() => new(
        world.TerrainGenerator.Seed,
        world.Edits,
        player.GetState(),
        camera.GetState(),
        timeOfDay.GetState(),
        player.Inventory.GetState(),
        towns.First.Villagers.GetState(),
        growth.GetState(),
        towns.First.GetState(),
        progression.GetState(),
        designs.GetState(),
        towns.GetNewTownsState(),
        oldMap.Mark);

    private bool HasChanged()
    {
        if (_saved is not Progress saved)
            return true;
        Progress current = GetProgress(world.Edits);
        return current.Edits != saved.Edits
            || current.InventoryRevision != saved.InventoryRevision
            || current.VillagersRevision != saved.VillagersRevision
            || current.PlayerPosition.DistanceTo(saved.PlayerPosition) > MinBlocksMoved;
    }

    private Progress GetProgress(WorldEdits edits) =>
        new(edits, player.Inventory.GetRevision(), towns.All.Sum(town => town.Villagers.Revision), player.Position);
}
