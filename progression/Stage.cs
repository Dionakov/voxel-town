using Godot;

namespace VoxelTown;

/// <summary>One step of the game: a few goals that guide the player, and what they unlock.</summary>
[Tool]
[GlobalClass]
public partial class Stage : Resource
{
    [Export]
    public string Name { get; set; } = null!;
    [Export]
    public int Order { get; set; }
    [Export]
    public Goal[] Goals { get; set; } = [];
    /// <summary>The recipes that the player gets for meeting the goals.</summary>
    [Export]
    public Recipe[] UnlockedRecipes { get; set; } = [];
    /// <summary>The message shown when all the goals are met.</summary>
    [Export]
    public string Reward { get; set; } = "";
}
