using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>Shows one kind of goods: how much is in the chests, and how much the town should keep.</summary>
public partial class GoodRow : HBoxContainer
{
    private const int IconSize = 28;
    private const int MaxGoal = 9999;
    private const float SellWidth = 76.0f;

    public WorkTask Task { get; }
    /// <summary>Whether somebody sells the goods that are marked for sale.</summary>
    public bool HasMerchant { get; set; }

    private readonly StockGoals _goals;
    private readonly ProductionLog _production;
    private readonly Sales _sales;
    private readonly IReadOnlyList<ItemDefinition> _outputs;
    private readonly TextureRect _icon = Widgets.Icon(null, IconSize);
    private readonly Label _lastDay = Widgets.Text(fontSize: Widgets.SmallFontSize);
    private readonly Label _stock = Widgets.Text();
    private readonly SpinBox _goal;
    private readonly Button _sell;

    public GoodRow(WorkTask task, StockGoals goals, ProductionLog production, Sales sales, ItemCatalog items)
    {
        Task = task;
        _goals = goals;
        _production = production;
        _sales = sales;
        _outputs = task.OutputItemIds.Select(items.Get).ToList();
        _goal = new SpinBox
        {
            MaxValue = MaxGoal,
            CustomArrowStep = task.GoalStep,
            UpdateOnTextChanged = true,
            SizeFlagsVertical = SizeFlags.ShrinkCenter,
            TooltipText = "How many to keep in the chests",
        };
        _goal.ValueChanged += goal =>
        {
            goals.SetGoal(task, (int)goal);
            Refresh();
        };
        _sell = Widgets.Button("Sell", ToggleSale);
        _sell.CustomMinimumSize = new Vector2(SellWidth, 0.0f);
        VBoxContainer texts = new();
        texts.AddThemeConstantOverride("separation", 0);
        texts.AddChild(Widgets.Text(task.Name));
        texts.AddChild(_lastDay);
        this.Row(_icon, texts.Expand(), _stock, Widgets.Text("of", color: Widgets.Muted), _goal, _sell);
    }

    public void Refresh()
    {
        int goal = _goals.GetGoal(Task);
        _goal.Value = goal;
        // The icons of blocks are only ready a moment after the game starts, so set the icon at each refresh.
        _icon.Texture = _outputs[0].Icon;
        _stock.Text = $"{_goals.CountStock(Task)}";
        _stock.AddThemeColorOverride("font_color", goal == 0 || _goals.IsBelowGoal(Task) ? Colors.White : Widgets.Good);
        _sell.Visible = _outputs.Any(item => item.CanBeSold);
        bool isForSale = _outputs.Any(_sales.IsForSale);
        _sell.Text = isForSale ? "Selling" : "Sell";
        _sell.AddThemeColorOverride("font_color", !isForSale ? Colors.White : HasMerchant ? Widgets.Good : Widgets.Idle);
        _sell.TooltipText = HasMerchant ? "Merchants sell it, down to half the goal" : "Needs somebody with the job of merchant, who sells it down to half the goal";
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
}
