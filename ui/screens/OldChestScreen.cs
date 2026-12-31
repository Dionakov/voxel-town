using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>Shows what the player just got from an old chest.</summary>
public partial class OldChestScreen : PanelScreen
{
    private readonly ItemCatalog _items;

    public OldChestScreen(ItemCatalog items) : base(new Vector2(440.0f, 0.0f), hasCloseButton: false)
    {
        _items = items;
        Title = "Old chest";
    }

    /// <param name="nextPlace">Describes the place where the old map leads. Null if there is no map.</param>
    public void Show(OldChestFind find, string? nextPlace)
    {
        Content.Clear();
        Content.AddChild(new HBoxContainer().Row([.. find.Goods.Select(stack => GearSlot.Create(stack.Item, stack.Item.DisplayName, stack.Count))]));
        if (find.Plans != null)
        {
            Content.Row(new HSeparator(), Widgets.Paragraph(find.DescribePlans(_items)));
        }
        if (nextPlace != null)
        {
            Content.Row(new HSeparator(), Widgets.Paragraph(nextPlace));
        }
        Content.AddChild(Widgets.MainButton("Take all", Close));
        Open();
    }
}
