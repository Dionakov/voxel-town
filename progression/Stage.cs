using Godot;

namespace VoxelTown;

/// <summary>A few goals that lead the player through the game, and what they unlock.</summary>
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
    /// <summary>Hidden until the goals are met.</summary>
    [Export]
    public Recipe[] UnlockedRecipes { get; set; } = [];
    /// <summary>Said when the goals are met.</summary>
    [Export]
    public string Reward { get; set; } = "";
}
