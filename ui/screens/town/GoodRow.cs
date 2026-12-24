using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>Shows one kind of goods: how much is in the chests, and how much the town should keep.</summary>
public partial class GoodRow : HBoxContainer
{
    private const int IconSize = 28;
    private const float GoalWidth = 56.0f;
    private const float SellWidth = 76.0f;

    public WorkTask Task { get; }
    /// <summary>Whether the town has a merchant who can sell it.</summary>
    public bool CanSell { get; set; }

    private readonly StockGoals _goals;
    private readonly ProductionLog _production;
    private readonly Sales _sales;
    private readonly IReadOnlyList<ItemDefinition> _outputs;
    private readonly TextureRect _icon = Widgets.Icon(null, IconSize);
    private readonly Label _lastDay = Widgets.Text(fontSize: Widgets.SmallFontSize);
    private readonly Label _stock = Widgets.Text();
    private readonly Label _goal = Widgets.Text();
    private readonly Button _less;
    private readonly Button _automatic;
    private readonly Button _sell;

    public GoodRow(WorkTask task, StockGoals goals, ProductionLog production, Sales sales, ItemCatalog items)
    {
        Task = task;
        _goals = goals;
        _production = production;
        _sales = sales;
        _outputs = task.OutputItemIds.Select(items.Get).ToList();
        _goal.CustomMinimumSize = new Vector2(GoalWidth, 0.0f);
        _less = Widgets.Button("-", () => ChangeGoal(-StockGoals.GoalStep));
        _automatic = Widgets.Button("Auto", () =>
        {
            goals.ForgetGoal(task);
            Refresh();
        });
        _automatic.TooltipText = "The goal grows with the town";
        _sell = Widgets.Button("Sell", ToggleSale);
        _sell.CustomMinimumSize = new Vector2(SellWidth, 0.0f);
        _sell.TooltipText = "Merchants sell it, down to half the goal";
        VBoxContainer texts = new();
        texts.AddThemeConstantOverride("separation", 0);
        texts.AddChild(Widgets.Text(task.Name));
        texts.AddChild(_lastDay);
        this.Row(_icon, texts.Expand(), _stock, _goal, _sell, _automatic, _less, Widgets.Button("+", () => ChangeGoal(StockGoals.GoalStep)));
    }

    public void Refresh()
    {
        int goal = _goals.GetGoal(Task);
        // The icons of blocks are only ready a moment after the game starts, so set the icon at each refresh.
        _icon.Texture = _outputs[0].Icon;
        _stock.Text = $"{_goals.CountStock(Task)}";
        _stock.AddThemeColorOverride("font_color", goal == 0 || _goals.IsBelowGoal(Task) ? Colors.White : Widgets.Good);
        _goal.Text = goal == 0 ? "no goal" : $"of {goal}";
        _goal.AddThemeColorOverride("font_color", Widgets.Muted);
        _less.Disabled = goal == 0;
        _automatic.Visible = _goals.IsChosen(Task) && Task.GoalPerVillager > 0.0;
        _sell.Visible = CanSell && _outputs.Any(item => item.CanBeSold);
        bool isForSale = _outputs.Any(_sales.IsForSale);
        _sell.Text = isForSale ? "Selling" : "Sell";
        _sell.AddThemeColorOverride("font_color", isForSale ? Widgets.Good : Colors.White);
        ShowLastDay();
    }

    private void ToggleSale()
    {
        bool isForSale = !_outputs.Any(_sales.IsForSale);
        foreach (ItemDefinition item in _outputs)
        {
            _sales.SetForSale(item, isForSale);
        }
        Refresh();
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
