namespace VoxelTown;

/// <summary>What the player can do with the block they aim at. Only for blocks where it isn't obvious.</summary>
/// <param name="Problem">Why breaking it gives nothing, or empty.</param>
public sealed record AimHint(string Name, string UseText = "", string BreakText = "", string Problem = "")
{
    /// <summary>Null for a block with nothing to say about.</summary>
    /// <param name="tool">In the player's hand.</param>
    public static AimHint? Describe(BlockType block, ToolStats tool)
    {
        bool canHarvest = BreakRules.CanHarvest(block, tool);
        string problem = canHarvest ? "" : $"Needs {NameTool(block.ToolKind)}";
        if (block.IsUsable)
            return new AimHint(block.Name, UseText: block.UseText);
        if (block.PickDrops.Length > 0)
            return new AimHint(block.Name, UseText: "Pick");
        if (block.ResourceNode != null)
            return new AimHint(block.Name, BreakText: canHarvest ? "Hold to mine" : "", Problem: problem);
        if (block.IsTrunk)
            return new AimHint(block.Name, BreakText: "Hold to fell the tree");
        if (block.GrowSeconds > 0.0)
            return new AimHint(block.Name, Problem: "Still growing");
        return canHarvest ? null : new AimHint(block.Name, Problem: problem);
    }

    private static string NameTool(ToolKind kind) => kind switch
    {
        ToolKind.Axe => "an axe",
        ToolKind.Pickaxe => "a pickaxe",
        _ => "a tool",
    };
}
