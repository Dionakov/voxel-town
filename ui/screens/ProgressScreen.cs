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
    /// <summary>The stage in the first card and how far each of its goals is, when the card was created.</summary>
    private (Stage? Stage, IReadOnlyList<(int Count, bool IsMet)> Goals) _shown = (null, []);
    private readonly Label _finishedTitle = Widgets.Heading("Done");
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
        Content.Row(_current, _finishedTitle, _finished, _betterRecipes);
    }

    protected override void Refresh()
    {
        ShowCurrent(_progression.CurrentStage);
        ShowFinished(_progression.FinishedStages);
        _finishedTitle.Visible = _progression.FinishedStages.Count > 0;
        _betterRecipes.Text = $"Better recipes found in ruins: {_progression.CountLearnedRecipes()} / {_progression.CountBetterRecipes()}";
    }

    /// <summary>Keeps the card as long as nothing changes. Otherwise, the details of a goal would close at each refresh.</summary>
    private void ShowCurrent(Stage? stage)
    {
        List<(int, bool)> goals = stage?.Goals.Select((goal, index) => (_progression.CountFor(goal), _progression.IsMet(index))).ToList() ?? [];
        if (_current.GetChildCount() > 0 && _shown.Stage == stage && _shown.Goals.SequenceEqual(goals))
            return;
        _shown = (stage, goals);
        _current.Clear();
        _current.AddChild(stage != null ? CreateCard(stage) : Widgets.Paragraph(Progression.FinishedText, color: Widgets.Good));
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
        FoldableContainer card = new() { Title = stage.Name, Folded = true, FoldableGroup = _oneOpen, FocusMode = FocusModeEnum.None };
        card.AddChild(rows);
        return card;
    }

    private PanelContainer CreateCard(Stage stage)
    {
        VBoxContainer rows = new VBoxContainer().Row([Widgets.Heading(stage.Name), .. GoalLines.Create(_progression)]);
        PanelContainer card = new() { ThemeTypeVariation = "Card" };
        card.AddChild(rows);
        if (stage.UnlockedRecipes.Length > 0)
        {
            rows.AddChild(Widgets.Heading("Unlocks"));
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
