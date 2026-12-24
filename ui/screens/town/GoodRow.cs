using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>One kind of goods: how much is in the chests, and how much to keep.</summary>
public partial class GoodRow : HBoxContainer
{
    private const int IconSize = 28;
    private const float GoalWidth = 56.0f;

    public WorkTask Task { get; }

    private readonly StockGoals _goals;
    private readonly ProductionLog _production;
    private readonly ItemDefinition _item;
    private readonly TextureRect _icon = Widgets.Icon(null, IconSize);
    private readonly Label _lastDay = Widgets.Text(fontSize: Widgets.SmallFontSize);
    private readonly Label _stock = Widgets.Text();
    private readonly Label _goal = Widgets.Text();
    private readonly Button _less;
    private readonly Button _automatic;

    public GoodRow(WorkTask task, StockGoals goals, ProductionLog production, ItemCatalog items)
    {
        Task = task;
        _goals = goals;
        _production = production;
        _item = items.Get(task.OutputItemIds[0]);
        _goal.CustomMinimumSize = new Vector2(GoalWidth, 0.0f);
        _less = Widgets.Button("-", () => ChangeGoal(-StockGoals.GoalStep));
        _automatic = Widgets.Button("Auto", () =>
        {
            goals.ForgetGoal(task);
            Refresh();
        });
        _automatic.TooltipText = "The goal grows with the town";
        VBoxContainer texts = new();
        texts.AddThemeConstantOverride("separation", 0);
        texts.AddChild(Widgets.Text(task.Name));
        texts.AddChild(_lastDay);
        this.Row(_icon, texts.Expand(), _stock, _goal, _automatic, _less, Widgets.Button("+", () => ChangeGoal(StockGoals.GoalStep)));
    }

    public void Refresh()
    {
        int goal = _goals.GetGoal(Task);
        // Block icons are drawn a moment after the game starts.
        _icon.Texture = _item.Icon;
        _stock.Text = $"{_goals.CountStock(Task)}";
        _stock.AddThemeColorOverride("font_color", goal == 0 || _goals.IsBelowGoal(Task) ? Colors.White : Widgets.Good);
        _goal.Text = goal == 0 ? "no goal" : $"of {goal}";
        _goal.AddThemeColorOverride("font_color", Widgets.Muted);
        _less.Disabled = goal == 0;
        _automatic.Visible = _goals.IsChosen(Task) && Task.GoalPerVillager > 0.0;
        ShowLastDay();
    }

    private void ShowLastDay()
    {
        int made = Task.OutputItemIds.Sum(_production.CountMade);
        int used = Task.OutputItemIds.Sum(_production.CountUsed);
        _lastDay.Visible = made > 0 || used > 0;
        _lastDay.Text = $"Last day: {made} made, {used} used";
        _lastDay.AddThemeColorOverride("font_color", used > made && _goals.IsBelowGoal(Task) ? Widgets.Bad : Widgets.Muted);
    }

    private void ChangeGoal(int change)
    {
        _goals.SetGoal(Task, _goals.GetGoal(Task) + change);
        Refresh();
    }
}
