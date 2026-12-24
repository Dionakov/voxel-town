using System;
using Godot;

namespace VoxelTown;

/// <summary>Something villagers do again and again, as long as the town has less than its goal.</summary>
[Tool]
[GlobalClass]
public abstract partial class WorkTask : Resource
{
    [Export]
    public string Name { get; set; } = null!;
    /// <summary>Who does it, such as "Woodcutter".</summary>
    [Export]
    public string Job { get; set; } = null!;
    /// <summary>The items it makes. Together they count towards the goal.</summary>
    [Export]
    public StringName[] OutputItemIds { get; set; } = [];
    /// <summary>How many to keep in the chests. The player can change it.</summary>
    [Export]
    public int DefaultGoal { get; set; }
    /// <summary>With more villagers than DefaultGoal is enough for, how many to keep for each of them.</summary>
    [Export]
    public double GoalPerVillager { get; set; }
    /// <summary>Done only when a construction site needs it. The player doesn't see it among the goals.</summary>
    [Export]
    public bool IsOnlyForSites { get; set; }
    /// <summary>The tool that makes this work faster. None if there is none.</summary>
    [Export]
    public ToolKind ToolKind { get; set; }
    [Export]
    public int Order { get; set; }

    /// <summary>The file name without extension. Saves use it, so don't rename the files.</summary>
    public string Id => ResourcePath.GetFile().GetBaseName();

    /// <summary>Whether the player got far enough in the game for it.</summary>
    public virtual bool IsUnlocked(Func<Recipe, bool> isRecipeUnlocked) => true;

    /// <param name="chest">The villager works around it.</param>
    public abstract ErrandChoice FindErrand(Worker worker, TownWork work, Vector3I chest);
}
