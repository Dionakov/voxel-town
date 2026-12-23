using Godot;

namespace VoxelTown;

/// <summary>One thing to do before the next stage.</summary>
[Tool]
[GlobalClass]
public partial class Goal : Resource
{
    [Export]
    public string Text { get; set; } = null!;
    [Export]
    public GoalKind Kind { get; set; }
    /// <summary>A deed, the key of a block or the id of an item, depending on the kind.</summary>
    [Export]
    public StringName Target { get; set; } = "";
    [Export]
    public int Count { get; set; } = 1;
}

public enum GoalKind
{
    /// <summary>Something the player does, reported with Progression.Report().</summary>
    Deed,
    /// <summary>Furniture, stations and chests that were put down.</summary>
    Fixture,
    /// <summary>Valid buildings, by their special block.</summary>
    Building,
    Villagers,
    VillagersWithJob,
    /// <summary>Items in the chests.</summary>
    Stock,
    /// <summary>Items the villagers made in the last day.</summary>
    MadePerDay,
    VillagersWithTool,
    VillagersWithCart,
    /// <summary>Like Building, with everything that makes them comfortable.</summary>
    ComfortableBuilding,
    /// <summary>Crews with somebody to lead them.</summary>
    Foremen,
    /// <summary>That minecarts brought to another chest.</summary>
    GoodsByMinecart,
    Towns,
    /// <summary>In every town but the first one.</summary>
    VillagersInNewTowns,
    /// <summary>That arrived because a town ordered them.</summary>
    GoodsBetweenTowns,
}
