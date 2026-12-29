using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>Shows how far the player is in the game: the finished stages, and the goals of the current one with what it unlocks.</summary>
public partial class ProgressScreen : PanelScreen
{
    private const int IconSize = 28;

    private readonly Progression _progression;
    private readonly ItemCatalog _items;
    private readonly VBoxContainer _rows = new();

    protected override string ToggleAction => "toggle_progress";

    public ProgressScreen(Progression progression, ItemCatalog items) : base(new Vector2(640.0f, 0.0f))
    {
        Title = "Progress";
        _progression = progression;
        _items = items;
        Content.AddChild(_rows);
    }

    protected override void Refresh()
    {
        _rows.Clear();
        if (_progression.FinishedStages.Count > 0)
        {
            _rows.AddChild(Widgets.Paragraph($"Done: {string.Join(", ", _progression.FinishedStages.Select(stage => stage.Name))}", Widgets.SmallFontSize, Widgets.Good));
        }
        _rows.AddChild(_progression.CurrentStage is Stage current ? CreateCard(current) : Widgets.Paragraph(Progression.FinishedText, color: Widgets.Good));
        _rows.AddChild(Widgets.Paragraph(
            $"Better recipes from old chests in ruins: {_progression.CountLearnedRecipes()} of {_progression.CountBetterRecipes()}",
            Widgets.SmallFontSize,
            Widgets.Muted));
    }

    private PanelContainer CreateCard(Stage stage)
    {
        VBoxContainer rows = new VBoxContainer().Row([Widgets.Text(stage.Name), .. GoalLines.Create(_progression)]);
        PanelContainer card = new() { ThemeTypeVariation = "Card" };
        card.AddChild(rows);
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
