namespace VoxelTown;

/// <summary>How a save stores an ItemStack.</summary>
public sealed record SavedStack(string ItemId, int Count)
{
    public static SavedStack? From(ItemStack? stack) =>
        stack == null ? null : new SavedStack(stack.Item.Id.ToString(), stack.Count);
}
