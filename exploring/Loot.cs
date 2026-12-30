using Godot;

namespace VoxelTown;

/// <summary>One kind of goods that an old chest can contain, and how many.</summary>
[Tool]
[GlobalClass]
public partial class Loot : Resource
{
    [Export]
    public StringName ItemId { get; set; } = null!;
    [Export]
    public int MinCount { get; set; } = 1;
    [Export]
    public int MaxCount { get; set; } = 1;

    /// <param name="ratio">How many times more than usual to give, as long as it fits in one stack.</param>
    public ItemStack Pick(ItemCatalog items, SeededRandom random, int ratio)
    {
        ItemDefinition item = items.Get(ItemId);
        return new ItemStack(item, Mathf.Min(ratio * random.NextInt(MinCount, MaxCount), item.MaxStack));
    }
}
