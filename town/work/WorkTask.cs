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
    /// <summary>The ids of the useful items that come along with this work, such as the fiber of a tree. They have no stock goal.</summary>
    [Export]
    public StringName[] ByproductIds { get; set; } = [];
    /// <summary>How much one click changes the stock goal.</summary>
    [Export]
    public int GoalStep { get; set; } = 10;
    /// <summary>The stock goal to suggest while there is none.</summary>
    public int FirstGoal => 2 * GoalStep;
    /// <summary>
    /// True for a task that is only done when a construction site needs its items. The player doesn't see its goal.
    /// </summary>
    [Export]
    public bool IsOnlyForSites { get; set; }
    /// <summary>The kind of tool that makes this work faster, or None.</summary>
    [Export]
    public ToolKind ToolKind { get; set; }
    /// <summary>Whether nobody can do this task without a tool of its ToolKind.</summary>
    public virtual bool NeedsTool => false;
    /// <summary>The id of the seeds that villagers plant in fields as a part of this work. Empty if they plant nothing.</summary>
    [Export]
    public StringName SeedsId { get; set; } = "";
    [Export]
    public int Order { get; set; }

    /// <summary>The file name without extension. Saves use it, so don't rename the files.</summary>
    public string Id => ResourcePath.GetFile().GetBaseName();

    /// <summary>Whether the player has unlocked this task.</summary>
    public virtual bool IsUnlocked(Func<Recipe, bool> isRecipeUnlocked) => true;

    /// <summary>
    /// How long the goods take, to compare it with the other jobs, such as "2 in 30 s". Empty if it depends on the place.
    /// </summary>
    public virtual string DescribeTime(Func<Recipe, bool> isRecipeUnlocked) => "";

    /// <param name="chest">The chest to work around.</param>
    public abstract ErrandChoice FindErrand(Worker worker, TownWork work, Vector3I chest);
}
