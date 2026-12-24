using Godot;

namespace VoxelTown;

[Tool]
[GlobalClass]
public partial class ItemSlot : PanelContainer
{
    [Export]
    public Color SelectedBorderColor { get; set; } = Colors.White;

    [ExportToolButton("Fill for editor")]
    public Callable FillForEditorButton => Callable.From(() => ShowStack(new ItemStack(ItemCatalog.Load().Get("stone"), 100)));

    private Color NotSelectedBorderColor { get; set; }

    public override void _Ready()
    {
        AddThemeStyleboxOverride("panel", (StyleBox)GetThemeStylebox("panel").Duplicate());
        StyleBoxFlat styleBox = (StyleBoxFlat)GetThemeStylebox("panel");
        NotSelectedBorderColor = styleBox.BorderColor;
    }

    public void ShowStack(ItemStack? stack)
    {
        if (stack == null)
        {
            GetNode<Label>("Count").Text = "";
            GetNode<TextureRect>("Icon").Texture = null;
        }
        else
        {
            GetNode<Label>("Count").Text = CountText(stack.Count);
            GetNode<TextureRect>("Icon").Texture = stack.Item.Icon;
        }
    }

    private static string CountText(int count) => count == 1 ? "" : $"{count}";

    public void SetSelected(bool selected)
    {
        StyleBoxFlat styleBox = (StyleBoxFlat)GetThemeStylebox("panel");
        if (selected)
        {
            styleBox.BorderColor = SelectedBorderColor;
        }
        else
        {
            styleBox.BorderColor = NotSelectedBorderColor;
        }
    }
}
