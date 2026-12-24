using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>
/// Shows how the town grew, with one bar per day. The player chooses between the villagers, the money
/// earned and each kind of goods.
/// </summary>
public partial class HistoryTab : VBoxContainer
{
    private const int IconSize = 24;
    private const float ChoicesWidth = 220.0f;

    /// <param name="ItemId">The item to show. Null for the number of villagers.</param>
    private sealed record Choice(StringName? ItemId, string Name, string Title, Texture2D? Icon);

    private static readonly Choice Villagers = new(null, "Villagers", "Villagers at the end of each day", null);

    private readonly TownHistory _history;
    private readonly ItemCatalog _items;
    private readonly Label _title = Widgets.Text();
    private readonly BarChart _chart = new BarChart { SizeFlagsVertical = SizeFlags.ExpandFill }.Expand();
    private readonly VBoxContainer _choices = new VBoxContainer().Row();
    private readonly HBoxContainer _content;
    private readonly Label _empty = Widgets.Paragraph("The first day isn't over yet. Come back tomorrow to see how the town grows.", color: Widgets.Muted);
    private IReadOnlyList<Choice> _shown = [];
    private Choice _choice = Villagers;

    public HistoryTab(TownHistory history, ItemCatalog items)
    {
        Name = "History";
        _history = history;
        _items = items;
        ScrollContainer scroll = Widgets.Scroll(_choices);
        scroll.SizeFlagsHorizontal = SizeFlags.Fill;
        scroll.CustomMinimumSize = new Vector2(ChoicesWidth, 0.0f);
        _content = new HBoxContainer { SizeFlagsVertical = SizeFlags.ExpandFill }.Row(scroll, new VBoxContainer().Row(_title, _chart).Expand());
        this.Row(_empty, _content);
    }

    public void Refresh()
    {
        int count = _history.Days.Count;
        _empty.Visible = count == 0;
        _content.Visible = count > 0;
        List<Choice> choices = ListChoices();
        if (!choices.SequenceEqual(_shown))
        {
            _shown = choices;
            ShowChoices();
        }
        List<int> values = _history.Days.Select(day => Count(day, _choice)).ToList();
        _title.Text = _choice.Title;
        _chart.Show(values, index => $"{DescribeDay(count - index)}: {Widgets.Format(values[index])}", DescribeDay(count), DescribeDay(1));
    }

    private static int Count(TownDay day, Choice choice) => choice.ItemId == null ? day.Villagers : day.Made.GetValueOrDefault(choice.ItemId);

    private static string DescribeDay(int daysAgo) => daysAgo == 1 ? "Yesterday" : $"{daysAgo} days ago";

    private List<Choice> ListChoices()
    {
        IReadOnlyList<StringName> made = _history.ListMade();
        IEnumerable<Choice> earned = made.Contains(Purse.CurrencyId) ? [new Choice(Purse.CurrencyId, "Toxels", "Toxels earned by merchants each day", null)] : [];
        IEnumerable<Choice> goods = made.Select(_items.Find).OfType<ItemDefinition>()
            .OrderBy(item => item.DisplayName, StringComparer.Ordinal)
            .Select(item => new Choice(item.Id, item.DisplayName, $"{item.DisplayName}: made each day", item.Icon));
        return [Villagers, .. earned, .. goods];
    }

    private void ShowChoices()
    {
        _choices.Clear();
        ButtonGroup group = new();
        foreach (Choice choice in _shown)
        {
            Button button = Widgets.Button(choice.Name, () => Choose(choice));
            button.ToggleMode = true;
            button.ButtonGroup = group;
            button.ButtonPressed = choice == _choice;
            button.Icon = choice.Icon;
            button.ExpandIcon = choice.Icon != null;
            button.AddThemeConstantOverride("icon_max_width", IconSize);
            button.Alignment = HorizontalAlignment.Left;
            _choices.AddChild(button.Expand());
        }
    }

    private void Choose(Choice choice)
    {
        _choice = choice;
        Refresh();
    }
}
