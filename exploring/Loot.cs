using Godot;

namespace VoxelTown;

/// <summary>Goods that an old chest can hold.</summary>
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

    public ItemStack Pick(ItemCatalog items, SeededRandom random) => new(items.Get(ItemId), random.NextInt(MinCount, MaxCount));
}
