using Godot;

namespace VoxelTown;

/// <summary>Collects the state of every system and writes it to the save of the world.</summary>
public class GameSaver(
    WorldSave save,
    World world,
    Player player,
    FirstPersonCamera camera,
    TimeOfDay timeOfDay,
    Growth growth,
    Town town,
    Progression progression,
    DesignBook designs,
    OldMap oldMap,
    FoundNodes foundNodes,
    Nights nights,
    Settlers settlers)
{
    /// <summary>False if a save exists but couldn't be read, so that a new world never overwrites it.</summary>
    public bool IsEnabled { get; init; } = true;

    /// <summary>Restores everything except the world and the town, which are restored when they start.</summary>
    public void Restore(WorldState state)
    {
        player.Restore(state.Player);
        camera.Restore(state.Camera);
        timeOfDay.Restore(state.Time);
        player.Inventory.Restore(state.Inventory);
        town.Villagers.Restore(state.Villagers);
        growth.Restore(state.Growth);
        progression.Restore(state.Progression);
        designs.Restore(state.Designs);
        foundNodes.Restore(state.FoundNodes);
        nights.ArePeaceful = state.HasPeacefulNights;
        if (state.Settlers != null)
        {
            settlers.Restore(state.Settlers);
        }
        if (state.OldMap != null)
        {
            oldMap.Restore(state.OldMap);
        }
    }

    /// <summary>Returns false if nothing was saved.</summary>
    public bool Save()
    {
        if (!IsEnabled)
        {
            GD.PushWarning($"Saving disabled: {save.GetFolder()} couldn't be loaded");
            return false;
        }
        return save.Write(GetState());
    }

    private WorldState GetState() => new(
        world.TerrainGenerator.Seed,
        player.GetState(),
        camera.GetState(),
        timeOfDay.GetState(),
        player.Inventory.GetState(),
        town.Villagers.GetState(),
        growth.GetState(),
        town.GetState(),
        progression.GetState(),
        designs.GetState(),
        oldMap.Mark,
        foundNodes.GetState(),
        nights.ArePeaceful,
        settlers.GetState())
    {
        Edits = world.Edits,
    };
}
