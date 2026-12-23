using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>Moves items between the bag and a chest.</summary>
public partial class ChestScreen : PanelScreen
{
    private const int SmallAmount = 10;

    private readonly Chests _chests;
    private readonly Inventory _inventory;
    private readonly VBoxContainer _bagItems = new();
    private readonly VBoxContainer _chestItems = new();
    private Vector3I _position;

    public ChestScreen(Chests chests, Inventory inventory) : base(new Vector2(860.0f, 460.0f))
    {
        _chests = chests;
        _inventory = inventory;
        HBoxContainer columns = new() { SizeFlagsVertical = SizeFlags.ExpandFill };
        columns.Row(CreateScroll(_bagItems), new VSeparator(), CreateScroll(_chestItems));
        Content.AddChild(columns);
    }

    public void Show(Vector3I position)
    {
        _position = position;
        Open();
    }

    protected override void Refresh()
    {
        if (_chests.Find(_position) is not Chest chest)
        {
            Close();
            return;
        }
        Title = $"Chest  -  {Chest.Capacity - chest.FreeSpace} of {Chest.Capacity}";
        _bagItems.Clear();
        _bagItems.Row([Widgets.Text("In your bag", color: Widgets.Muted), .. ListBag().Select(item => CreateRow(item, _inventory.CountOf(item), "Put", count => Put(chest, item, count)))]);
        _chestItems.Clear();
        _chestItems.Row([Widgets.Text("In the chest", color: Widgets.Muted), .. chest.Counts.OrderBy(entry => entry.Key.DisplayName).Select(entry => CreateRow(entry.Key, entry.Value, "Take", count => Take(chest, entry.Key, count)))]);
    }

    private static ScrollContainer CreateScroll(VBoxContainer content)
    {
        ScrollContainer scroll = new() { HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
        scroll.AddChild(content.Expand());
        return scroll.Expand();
    }

    private IEnumerable<ItemDefinition> ListBag() => _inventory.ListItems().Where(item => item.Tool == null);

    private static Control CreateRow(ItemDefinition item, int count, string verb, System.Action<int> move)
    {
        HBoxContainer row = new HBoxContainer().Row(Widgets.Icon(item.Icon, 36), Widgets.Text($"{item.DisplayName} ×{count}").Expand());
        if (count > SmallAmount)
        {
            row.AddChild(Widgets.Button($"{verb} {SmallAmount}", () => move(SmallAmount)));
        }
        row.AddChild(Widgets.Button($"{verb} all", () => move(count)));
        return row;
    }

    private void Put(Chest chest, ItemDefinition item, int count)
    {
        int available = Mathf.Min(count, _inventory.CountOf(item));
        int leftover = chest.Add(item, available);
        _inventory.Remove(item, available - leftover);
        RefreshSoon();
    }

    private void Take(Chest chest, ItemDefinition item, int count)
    {
        int taken = chest.Take(item, count);
        int leftover = _inventory.Add(item, taken);
        chest.Add(item, leftover);
        RefreshSoon();
    }
}
