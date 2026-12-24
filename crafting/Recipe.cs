using Godot;

namespace VoxelTown;

/// <summary>What turns some items into others, for the player and for villagers.</summary>
[Tool]
[GlobalClass]
public partial class Recipe : Resource
{
    [Export]
    public StringName OutputItemId { get; set; } = null!;
    [Export]
    public int OutputCount { get; set; } = 1;
    [Export]
    public Ingredient[] Ingredients { get; set; } = [];
    /// <summary>The key of the block to work at, or empty when hands are enough.</summary>
    [Export]
    public StringName Station { get; set; } = "";
    /// <summary>For a villager. The player crafts at once.</summary>
    [Export]
    public double Seconds { get; set; } = 5.0;
    /// <summary>Where it stands in the list, first to last.</summary>
    [Export]
    public int Order { get; set; }

    /// <summary>The usual recipe, for a better one that the player only learns from old plans. Else null.</summary>
    [Export]
    public Recipe? Improves { get; set; }

    /// <summary>The file name without extension.</summary>
    public string Id => ResourcePath.GetFile().GetBaseName();
}
