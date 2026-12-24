using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>Shows the stages of the game: the finished ones, the current one, and what the next ones will unlock.</summary>
public partial class StagesTab : VBoxContainer
{
    /// <summary>
    /// How many of the next stages are described. The later ones are only counted, so that they stay a surprise.
    /// </summary>
    private const int ShownAhead = 3;
    private const int IconSize = 28;

    private readonly Progression _progression;
    private readonly ItemCatalog _items;
    private readonly VBoxContainer _rows = new VBoxContainer().Row();

    public StagesTab(Progression progression, ItemCatalog items)
    {
        Name = "Goals";
        _progression = progression;
        _items = items;
        ScrollContainer scroll = Widgets.Scroll(_rows.Expand());
        scroll.SizeFlagsVertical = SizeFlags.ExpandFill;
        this.Row(scroll);
    }

    public void Refresh()
    {
        _rows.Clear();
        if (_progression.FinishedStages.Count > 0)
        {
            _rows.AddChild(Widgets.Paragraph($"Done: {string.Join(", ", _progression.FinishedStages.Select(stage => stage.Name))}", Widgets.SmallFontSize, Widgets.Good));
        }
        if (_progression.CurrentStage is Stage current)
        {
            _rows.AddChild(CreateCard(current, "Now", GoalLines.Create(_progression)));
        }
        foreach (Stage stage in _progression.NextStages.Take(ShownAhead))
        {
            _rows.AddChild(CreateCard(stage, "Later", stage.Goals.Select(goal => Widgets.Paragraph(goal.Text, Widgets.SmallFontSize, Widgets.Muted))));
        }
        int hidden = _progression.NextStages.Count - ShownAhead;
        if (hidden > 0)
        {
            _rows.AddChild(Widgets.Text($"And {Widgets.Count(hidden, "stage")} after that", Widgets.SmallFontSize, Widgets.Muted));
        }
        _rows.AddChild(Widgets.Paragraph(
            $"Better recipes from old chests in ruins: {_progression.CountLearnedRecipes()} of {_progression.CountBetterRecipes()}",
            Widgets.SmallFontSize,
            Widgets.Muted));
    }

    private PanelContainer CreateCard(Stage stage, string when, IEnumerable<Control> goals)
    {
        VBoxContainer rows = new VBoxContainer().Row(
            new HBoxContainer().Row(Widgets.Text(stage.Name).Expand(), Widgets.Text(when, Widgets.SmallFontSize, Widgets.Muted)));
        PanelContainer card = new() { ThemeTypeVariation = "Card" };
        card.AddChild(rows.Row([.. goals]));
        if (stage.UnlockedRecipes.Length > 0)
        {
            rows.AddChild(CreateUnlocks(stage));
        }
        return card;
    }

    private HFlowContainer CreateUnlocks(Stage stage)
    {
        HFlowContainer unlocks = new();
        unlocks.AddChild(Widgets.Text("Then you can make:", Widgets.SmallFontSize, Widgets.Idle));
        foreach (ItemDefinition item in stage.UnlockedRecipes.Select(recipe => _items.Get(recipe.OutputItemId)).Distinct())
        {
            unlocks.AddChild(new HBoxContainer().Row(Widgets.Icon(item.Icon, IconSize), Widgets.Text(item.DisplayName, Widgets.SmallFontSize)));
        }
        return unlocks;
    }
}
