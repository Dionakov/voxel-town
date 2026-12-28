using Godot;

namespace VoxelTown;

/// <summary>One goal of a stage. The player must meet all the goals to reach the next stage.</summary>
[Tool]
[GlobalClass]
public partial class Goal : Resource
{
    [Export]
    public string Text { get; set; } = null!;
    [Export]
    public GoalKind Kind { get; set; }
    /// <summary>
    /// What the goal counts. Depending on the kind, it is the name of a deed, the key
    /// of a block or the id of an item.
    /// </summary>
    [Export]
    public StringName Target { get; set; } = "";
    [Export]
    public int Count { get; set; } = 1;
}

public enum GoalKind
{
    /// <summary>An action of the player, reported with Progression.Report().</summary>
    Deed,
    /// <summary>A placed block, such as furniture, a station or a chest.</summary>
    Fixture,
    /// <summary>A valid building, given by the key of its special block.</summary>
    Building,
    Villagers,
    VillagersWithJob,
    /// <summary>A number of items in the chests.</summary>
    Stock,
    /// <summary>A number of items that the villagers made during the last day.</summary>
    MadePerDay,
    VillagersWithTool,
    VillagersWithCart,
    /// <summary>A building that is valid and has everything that makes it comfortable.</summary>
    ComfortableBuilding,
    /// <summary>Crews that have a foreman.</summary>
    Foremen,
    /// <summary>Items that minecarts brought to another chest.</summary>
    GoodsByMinecart,
    Towns,
    /// <summary>Villagers in all the towns except the first one.</summary>
    VillagersInNewTowns,
    /// <summary>Items that carriers delivered between towns.</summary>
    GoodsBetweenTowns,
    /// <summary>Chests right beside a resource node, given by the kind of the node, such as iron.</summary>
    Outposts,
    /// <summary>Kinds of goods for which the player set a stock goal.</summary>
    StockGoals,
}
