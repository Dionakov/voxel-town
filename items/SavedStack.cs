using Godot;

namespace VoxelTown;

/// <summary>How a save stores an ItemStack.</summary>
public sealed record SavedStack(string ItemId, int Count)
{
    public static SavedStack? From(ItemStack? stack) =>
        stack == null ? null : new SavedStack(stack.Item.Id.ToString(), stack.Count);

    public static Variant Export(SavedStack? stack) =>
        stack == null ? default(Variant) : new Godot.Collections.Array { stack.ItemId, stack.Count };

    /// <summary>Null for a slot that is empty or can't be read.</summary>
    public static SavedStack? Import(Variant saved)
    {
        if (saved.VariantType == Variant.Type.Nil)
            return null;
        if (saved.VariantType != Variant.Type.Array || saved.AsGodotArray() is not [var itemId, var count]
            || itemId.VariantType != Variant.Type.String || !count.IsNumber())
        {
            GD.PushWarning($"Inventory: unreadable saved slot {saved}, loaded as empty");
            return null;
        }
        return new SavedStack((string)itemId, (int)count);
    }
}
