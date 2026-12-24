using System;
using Godot;

namespace VoxelTown;

/// <summary>A task that villagers repeat as long as the town has less than its stock goal.</summary>
[Tool]
[GlobalClass]
public abstract partial class WorkTask : Resource
{
    [Export]
    public string Name { get; set; } = null!;
    /// <summary>The name of the job that does this task, such as "Woodcutter".</summary>
    [Export]
    public string Job { get; set; } = null!;
    /// <summary>The ids of the items it makes. Their counts are added up to compare with the goal.</summary>
    [Export]
    public StringName[] OutputItemIds { get; set; } = [];
    /// <summary>How many items to keep in the chests, unless the player sets another goal.</summary>
    [Export]
    public int DefaultGoal { get; set; }
    /// <summary>The goal grows to this many items for each villager, once that is more than DefaultGoal.</summary>
    [Export]
    public double GoalPerVillager { get; set; }
    /// <summary>
    /// True for a task that is only done when a construction site needs its items. The player doesn't see its goal.
    /// </summary>
    [Export]
    public bool IsOnlyForSites { get; set; }
    /// <summary>The kind of tool that makes this work faster, or None.</summary>
    [Export]
    public ToolKind ToolKind { get; set; }
    [Export]
    public int Order { get; set; }

    /// <summary>The file name without extension. Saves use it, so don't rename the files.</summary>
    public string Id => ResourcePath.GetFile().GetBaseName();

    /// <summary>Whether the player has unlocked this task.</summary>
    public virtual bool IsUnlocked(Func<Recipe, bool> isRecipeUnlocked) => true;

    /// <param name="chest">The chest to work around.</param>
    public abstract ErrandChoice FindErrand(Worker worker, TownWork work, Vector3I chest);
}
