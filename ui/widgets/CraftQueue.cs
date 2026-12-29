using Godot;

namespace VoxelTown;

/// <summary>Shows what the player asked to craft, in order. A click on an order cancels it.</summary>
public partial class CraftQueue : ScrollContainer
{
    private const float Height = 48.0f;

    private readonly Crafter _crafter;
    private readonly RowList<CraftOrder, CraftOrderButton> _orders;

    public CraftQueue(Crafter crafter, ItemCatalog items)
    {
        _crafter = crafter;
        // The height stays the same with no order at all, so that the recipes below don't move.
        CustomMinimumSize = new Vector2(0.0f, Height);
        VerticalScrollMode = ScrollMode.Disabled;
        HBoxContainer row = new();
        AddChild(row);
        _orders = new RowList<CraftOrder, CraftOrderButton>(
            row,
            order => new CraftOrderButton(order, crafter, items.Get(order.Recipe.OutputItemId)),
            button => button.Refresh());
    }

    public override void _Process(double delta) => Refresh();

    public void Refresh() => _orders.Show(_crafter.Orders);
}
