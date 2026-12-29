using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>Shows how far the player is in the game: the goals of the current stage with what it unlocks, and the same for the finished stages.</summary>
public partial class ProgressScreen : PanelScreen
{
    private const int IconSize = 28;

    private readonly Progression _progression;
    private readonly ItemCatalog _items;
    private readonly VBoxContainer _current = new();
    private readonly VBoxContainer _finished = new();
    /// <summary>Folds the other finished stages when the player opens one, so that the screen stays short.</summary>
    private readonly FoldableGroup _oneOpen = new() { AllowFoldingAll = true };
    private readonly Label _betterRecipes = Widgets.Paragraph("", Widgets.SmallFontSize, Widgets.Muted);

    protected override string ToggleAction => "toggle_progress";

    public ProgressScreen(Progression progression, ItemCatalog items) : base(new Vector2(640.0f, 0.0f))
    {
        Title = "Progress";
        _progression = progression;
        _items = items;
        Content.Row(_current, _finished, _betterRecipes);
    }

    protected override void Refresh()
    {
        _current.Clear();
        _current.AddChild(_progression.CurrentStage is Stage current ? CreateCard(current) : Widgets.Paragraph(Progression.FinishedText, color: Widgets.Good));
        ShowFinished(_progression.FinishedStages);
        _betterRecipes.Text = $"Better recipes from old chests in ruins: {_progression.CountLearnedRecipes()} of {_progression.CountBetterRecipes()}";
    }

    /// <summary>Adds only the stages that are missing, so that the one that the player opened stays open.</summary>
    private void ShowFinished(IReadOnlyList<Stage> stages)
    {
        if (stages.Count < _finished.GetChildCount())
        {
            _finished.Clear();
        }
        foreach (Stage stage in stages.Skip(_finished.GetChildCount()))
        {
            _finished.AddChild(CreateFolded(stage));
        }
    }

    private FoldableContainer CreateFolded(Stage stage)
    {
        VBoxContainer rows = new VBoxContainer().Row([.. GoalLines.CreateFinished(stage), Widgets.Paragraph(stage.Reward, Widgets.SmallFontSize, Widgets.Idle), CreateItems(stage)]);
        FoldableContainer card = new() { Title = $"{stage.Name}: done", Folded = true, FoldableGroup = _oneOpen, FocusMode = FocusModeEnum.None };
        card.AddChild(rows);
        return card;
    }

    private PanelContainer CreateCard(Stage stage)
    {
        VBoxContainer rows = new VBoxContainer().Row([Widgets.Text(stage.Name), .. GoalLines.Create(_progression)]);
        PanelContainer card = new() { ThemeTypeVariation = "Card" };
        card.AddChild(rows);
        if (stage.UnlockedRecipes.Length > 0)
        {
            rows.AddChild(Widgets.Text("Then you can make:", Widgets.SmallFontSize, Widgets.Idle));
            rows.AddChild(CreateItems(stage));
        }
        return card;
    }

    /// <summary>Shows the items that the stage lets the player make.</summary>
    private HFlowContainer CreateItems(Stage stage)
    {
        HFlowContainer unlocks = new();
        foreach (ItemDefinition item in stage.UnlockedRecipes.Select(recipe => _items.Get(recipe.OutputItemId)).Distinct())
        {
            unlocks.AddChild(new HBoxContainer().Row(Widgets.Icon(item.Icon, IconSize), Widgets.Text(item.DisplayName, Widgets.SmallFontSize)));
        }
        return unlocks;
    }
}
