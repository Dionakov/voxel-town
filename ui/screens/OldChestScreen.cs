using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>Shows what the player just got from an old chest.</summary>
public partial class OldChestScreen : PanelScreen
{
    private const int IconSize = 48;

    private readonly ItemCatalog _items;

    public OldChestScreen(ItemCatalog items) : base(new Vector2(520.0f, 0.0f), hasCloseButton: false)
    {
        _items = items;
        Title = "Old chest";
    }

    /// <param name="nextPlace">Describes the place where the old map leads. Null if there is no map.</param>
    public void Show(OldChestFind find, string? nextPlace)
    {
        Content.Clear();
        Content.Row([.. find.Goods.Select(CreateRow), Widgets.Text(Widgets.FormatToxels(find.Toxels), color: Widgets.Good)]);
        if (find.Plans != null)
        {
            Content.Row(new HSeparator(), Widgets.Paragraph(find.DescribePlans(_items)));
        }
        if (nextPlace != null)
        {
            Content.Row(new HSeparator(), Widgets.Paragraph(nextPlace));
        }
        Content.AddChild(Widgets.Button("Take it all", Close));
        Open();
    }

    private static HBoxContainer CreateRow(ItemStack stack) =>
        new HBoxContainer().Row(Widgets.Icon(stack.Item.Icon, IconSize), Widgets.Text($"{stack.Item.DisplayName} ×{stack.Count}"));
}
