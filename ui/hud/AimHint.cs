namespace VoxelTown;

/// <summary>
/// Describes what the player can do with the block they aim at, or how a construction site gets on. It only exists
/// where this isn't obvious.
/// </summary>
/// <param name="Problem">Why breaking the block would give nothing, or why a site has stopped. Empty if there is no problem.</param>
/// <param name="Detail">More about it, shown under the name. Empty if there is nothing to add.</param>
public sealed record AimHint(string Name, string UseText = "", string BreakText = "", string Problem = "", string Detail = "")
{
    /// <summary>The hint for a block. Null if there is nothing to explain.</summary>
    /// <param name="tool">The tool in the player's hand.</param>
    /// <param name="isInTree">Whether the block belongs to a tree that falls at once. A log in a wall doesn't.</param>
    public static AimHint? Describe(BlockType block, ToolStats tool, bool isInTree = false)
    {
        bool canHarvest = BreakRules.CanHarvest(block, tool);
        string problem = canHarvest ? "" : $"Needs {NameTool(block.ToolKind)}";
        if (block.IsUsable)
            return new AimHint(block.Name, UseText: block.UseText);
        if (block.IsClimbable)
            return new AimHint(block.Name, UseText: "Hold to take the column down");
        if (block.PickDrops.Length > 0)
            return new AimHint(block.Name, UseText: block.IsTreePart ? "Hold to shake the tree" : "Pick");
        if (block.ResourceNode != null)
            return new AimHint(block.Name, BreakText: canHarvest ? "Hold to mine" : "", Problem: problem);
        if (block.IsTrunk && isInTree)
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
