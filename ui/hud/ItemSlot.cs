using Godot;

namespace VoxelTown;

[Tool]
[GlobalClass]
public partial class ItemSlot : PanelContainer
{
    [Export]
    public Color SelectedBorderColor { get; set; } = Colors.White;

    [ExportToolButton("Fill for editor")]
    public Callable FillForEditorButton => Callable.From(() => ShowStack(new ItemStack(ItemCatalog.Load().Find("stone"), 100)));

    public Color NotSelectedBorderColor { get; set; }

    public override void _Ready()
    {
        AddThemeStyleboxOverride("panel", (StyleBox)GetThemeStylebox("panel").Duplicate());
        StyleBoxFlat styleBox = GetThemeStylebox("panel") as StyleBoxFlat;
        NotSelectedBorderColor = styleBox.BorderColor;
    }

    public void ShowStack(ItemStack stack)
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

    public static string CountText(int count) => count == 1 ? "" : $"{count}";

    public void SetSelected(bool selected)
    {
        StyleBoxFlat styleBox = GetThemeStylebox("panel") as StyleBoxFlat;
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
