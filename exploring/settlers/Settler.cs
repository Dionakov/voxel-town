using Godot;

namespace VoxelTown;

/// <summary>Somebody who lives in a ruin far away, and joins the town in exchange for some goods.</summary>
[Tool]
[GlobalClass]
public partial class Settler : Resource
{
    [Export]
    public string PersonName { get; set; } = null!;
    /// <summary>The trait that only this settler has. It tells them apart from everybody else.</summary>
    [Export]
    public string TraitId { get; set; } = null!;
    /// <summary>The name of the kind of ruin where they live.</summary>
    [Export]
    public string Ruin { get; set; } = null!;
    /// <summary>The job in which they are a master. Empty for none.</summary>
    [Export]
    public string MasteredJob { get; set; } = "";
    /// <summary>What they say to the player.</summary>
    [Export]
    public string Greeting { get; set; } = "";
    /// <summary>The goods that they want before they join.</summary>
    [Export]
    public Ingredient[] Wishes { get; set; } = [];
}
