using System.Collections.Generic;
using Godot;

namespace VoxelTown;

/// <summary>Gathers what every system wants to keep and writes it to the world's save.</summary>
/// <param name="parts">Each part saves its own section of the world file, under this name.</param>
public class GameSaver(WorldSave save, World world, Player player, Villagers villagers, IReadOnlyDictionary<string, ISavedPart> parts)
{
    /// <summary>What tells that there's something new to save.</summary>
    private readonly record struct Progress(int EditRevision, int InventoryRevision, int VillagersRevision, Vector3 PlayerPosition);

    private const float MinBlocksMoved = 1.0f;

    private Progress? _saved;

    /// <summary>False when a save exists but couldn't be read: never overwrite it with a new world.</summary>
    public bool IsEnabled { get; init; } = true;

    /// <summary>Gives each part its section back. The world must already have its seed and its edits.</summary>
    public void Restore(WorldSave.State state)
    {
        foreach ((string sectionName, ISavedPart part) in parts)
        {
            if (state.Sections.TryGetValue(sectionName, out Godot.Collections.Dictionary section))
            {
                part.ImportData(section);
            }
        }
        _saved = GetProgress();
    }

    /// <summary>Returns false if nothing was saved.</summary>
    public bool Save()
    {
        if (!IsEnabled)
        {
            GD.PushWarning($"Saving disabled: {save.GetFolder()} couldn't be loaded");
            return false;
        }
        WorldSave.State state = new();
        state.TerrainSeed = world.TerrainSeed;
        state.Edits = world.GetEdits();
        foreach ((string sectionName, ISavedPart part) in parts)
        {
            state.Sections[sectionName] = part.ExportData();
        }
        if (!save.Write(state))
            return false;
        _saved = GetProgress();
        return true;
    }

    public void SaveIfChanged()
    {
        if (HasChanged())
        {
            Save();
        }
    }

    private bool HasChanged()
    {
        if (_saved is not Progress saved)
            return true;
        Progress current = GetProgress();
        return current.EditRevision != saved.EditRevision
            || current.InventoryRevision != saved.InventoryRevision
            || current.VillagersRevision != saved.VillagersRevision
            || current.PlayerPosition.DistanceTo(saved.PlayerPosition) > MinBlocksMoved;
    }

    private Progress GetProgress() =>
        new(world.GetEditRevision(), player.Inventory.GetRevision(), villagers.Revision, player.Position);
}
