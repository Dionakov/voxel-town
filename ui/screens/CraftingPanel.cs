using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>
/// Shows the recipes that can be made here, grouped by the station where they are made. The player can also show the
/// others, and filter them by category.
/// </summary>
public partial class CraftingPanel : VBoxContainer
{
    private readonly record struct Group(StringName Station, HBoxContainer Heading, IReadOnlyList<RecipeRow> Rows);

    private readonly Crafter _crafter;
    private readonly ItemCatalog _items;
    private readonly Progression _progression;
    private readonly List<Group> _groups;
    /// <summary>The categories to show. Empty to show them all.</summary>
    private readonly HashSet<RecipeCategory> _chosen = [];
    private readonly CheckButton _showAll = new() { Text = "Show what other stations make", FocusMode = FocusModeEnum.None };
    private readonly Label _nothing = Widgets.Paragraph("", Widgets.SmallFontSize, Widgets.Muted);
    private readonly Label _nextStage = Widgets.Paragraph("", Widgets.SmallFontSize, Widgets.Muted);

    /// <summary>The only station to show recipes for. Null to show everything that can be made here.</summary>
    public StringName? Station
    {
        get;
        set
        {
            field = value;
            _showAll.Visible = value == null;
        }
    }

    public CraftingPanel(RecipeCatalog recipes, Crafter crafter, Inventory inventory, ItemCatalog items, Progression progression)
    {
        _crafter = crafter;
        _items = items;
        _progression = progression;
        VBoxContainer list = new();
        list.Row();
        _groups = recipes.All
            .GroupBy(recipe => recipe.Station, recipe => new RecipeRow(recipe, crafter, inventory, items))
            .Select(rows => new Group(rows.Key, new HBoxContainer(), rows.ToList()))
            .ToList();
        foreach (Group group in _groups)
        {
            list.Row([group.Heading, .. group.Rows]);
        }
        list.Row(_nothing, _nextStage);
        _showAll.Toggled += _ => Refresh();
        ScrollContainer scroll = Widgets.Scroll(list);
        scroll.SizeFlagsVertical = SizeFlags.ExpandFill;
        this.Row(new CraftingBar(crafter, isHiddenWhenIdle: false), new CraftQueue(crafter, items), CreateFilters(), _showAll, scroll);
    }

    private HBoxContainer CreateFilters()
    {
        HBoxContainer filters = new();
        foreach (RecipeCategory category in Enum.GetValues<RecipeCategory>())
        {
            Button button = new() { Text = category.ToString(), ToggleMode = true, FocusMode = FocusModeEnum.None };
            button.AddThemeFontSizeOverride("font_size", Widgets.SmallFontSize);
            button.Toggled += isOn => Choose(category, isOn);
            filters.AddChild(button);
        }
        return filters;
    }

    private void Choose(RecipeCategory category, bool isOn)
    {
        if (isOn)
        {
            _chosen.Add(category);
        }
        else
        {
            _chosen.Remove(category);
        }
        Refresh();
    }

    public void Refresh()
    {
        foreach (Group group in _groups)
        {
            foreach (RecipeRow row in group.Rows)
            {
                row.Visible = IsShown(row.Recipe);
                row.Refresh();
            }
            group.Heading.Visible = group.Rows.Any(row => row.Visible);
            ShowHeading(group);
        }
        _nothing.Visible = !_groups.Any(group => group.Heading.Visible);
        _nothing.Text = _showAll.ButtonPressed ? "You know no recipe of this kind yet." : "Nothing of this kind can be made here.";
        ShowNextStage();
    }

    private bool IsShown(Recipe recipe) =>
        _progression.IsUnlocked(recipe)
        && (Station == null ? _showAll.ButtonPressed || _crafter.IsStationInReach(recipe) : recipe.Station == Station)
        && (_chosen.Count == 0 || _chosen.Contains(recipe.Category));

    private void ShowHeading(Group group)
    {
        group.Heading.Clear();
        string station = group.Station.IsEmpty ? "" : BlockRegistry.GetByKey(group.Station).Name.ToLower();
        group.Heading.AddChild(Widgets.Text(station == "" ? "By hand" : $"At {Words.WithArticle(station)}", color: Widgets.Muted).Expand());
        if (!_crafter.IsStationInReach(group.Rows[0].Recipe))
        {
            group.Heading.AddChild(Widgets.Text($"Stand next to {Words.WithArticle(station)}", Widgets.SmallFontSize, Widgets.Bad));
        }
    }

    private void ShowNextStage()
    {
        IEnumerable<string> names = (_progression.CurrentStage?.UnlockedRecipes ?? []).Select(recipe => _items.Get(recipe.OutputItemId).DisplayName.ToLower()).Distinct();
        string nextNames = string.Join(", ", names);
        _nextStage.Visible = nextNames != "";
        _nextStage.Text = $"After \"{_progression.CurrentStage?.Name}\": {nextNames}.";
    }
}
