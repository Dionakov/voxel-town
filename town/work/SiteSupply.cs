namespace VoxelTown;

/// <summary>How the town gets some of the blocks that a design needs.</summary>
/// <param name="Explanation">What the blocks wait for, and what the player can do about it. Empty if they are ready.</param>
public sealed record SiteSupply(ItemDefinition Item, int Count, SiteSupplyState State, string Explanation = "")
{
    public string Describe() => $"{Count} {Item.DisplayName.ToLower()}{(Explanation == "" ? "" : $": {Explanation}")}";
}

public enum SiteSupplyState
{
    /// <summary>In a chest, or a villager is bringing or making it.</summary>
    Ready,
    /// <summary>The ingredients are in the chests, and somebody can make it.</summary>
    CanBeMade,
    /// <summary>Somebody in town is going to bring what is missing.</summary>
    Waiting,
    /// <summary>Nothing happens until the player does something.</summary>
    Blocked,
}
