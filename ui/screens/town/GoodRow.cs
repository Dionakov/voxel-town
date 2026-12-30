using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>Shows one kind of goods: how much is in the chests, and how much the town should keep.</summary>
public partial class GoodRow : HBoxContainer
{
    private const int IconSize = 28;
    private const int MaxGoal = 9999;

    public WorkTask Task { get; }

    private readonly StockGoals _goals;
    private readonly ProductionLog _production;
    private readonly IReadOnlyList<ItemDefinition> _outputs;
    private readonly TextureRect _icon = Widgets.Icon(null, IconSize);
    /// <summary>How long a villager takes, or a plant.</summary>
    private readonly Label _time = Widgets.Text(fontSize: Widgets.SmallFontSize, color: Widgets.Muted);
    private readonly Label _lastDay = Widgets.Text(fontSize: Widgets.SmallFontSize);
    private readonly Label _stock = Widgets.Text();
    private readonly SpinBox _goal;

    public GoodRow(WorkTask task, StockGoals goals, ProductionLog production, ItemCatalog items)
    {
        Task = task;
        _goals = goals;
        _production = production;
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
        VBoxContainer texts = new();
        texts.AddThemeConstantOverride("separation", 0);
        texts.AddChild(new HBoxContainer().Row(Widgets.Text(task.Name), _time));
        texts.AddChild(_lastDay);
        this.Row(_icon, texts.Expand(), _stock, Widgets.Text("of", color: Widgets.Muted), _goal);
    }

    public void Refresh()
    {
        int goal = _goals.GetGoal(Task);
        _goal.Value = goal;
        // The icons of blocks are only ready a moment after the game starts, so set the icon at each refresh.
        _icon.Texture = _outputs[0].Icon;
        _stock.Text = $"{_goals.CountStock(Task)}";
        _stock.AddThemeColorOverride("font_color", goal == 0 || _goals.IsBelowGoal(Task) ? Colors.White : Widgets.Good);
        _time.Text = Task.DescribeTime(_goals.IsRecipeUnlocked);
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
}
