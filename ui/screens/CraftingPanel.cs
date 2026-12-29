using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>Shows the recipes, grouped by the station where they are made.</summary>
public partial class CraftingPanel : VBoxContainer
{
    private readonly record struct Group(StringName Station, HBoxContainer Heading, IReadOnlyList<RecipeRow> Rows);

    private readonly Crafter _crafter;
    private readonly ItemCatalog _items;
    private readonly Progression _progression;
    private readonly List<Group> _groups;
    private readonly Label _nextStage = Widgets.Paragraph("", Widgets.SmallFontSize, Widgets.Muted);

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
        list.AddChild(_nextStage);
        ScrollContainer scroll = Widgets.Scroll(list);
        scroll.SizeFlagsVertical = SizeFlags.ExpandFill;
        this.Row(new CraftingBar(crafter, hasStopButton: true), scroll);
    }

    public void Refresh()
    {
        foreach (Group group in _groups)
        {
            foreach (RecipeRow row in group.Rows)
            {
                row.Visible = _progression.IsUnlocked(row.Recipe);
                row.Refresh();
            }
            group.Heading.Visible = group.Rows.Any(row => row.Visible);
            ShowHeading(group);
        }
        ShowNextStage();
    }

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
