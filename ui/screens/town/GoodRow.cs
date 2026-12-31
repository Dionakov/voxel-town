using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>
/// Shows one kind of goods: how much is in the chests compared to the goal, and what the town made and used. The goal can be changed
/// while the mouse is on the row.
/// </summary>
public partial class GoodRow : HBoxContainer
{
    public const float Height = 32.0f;
    public const float StockWidth = 236.0f;
    public const float NumberWidth = 44.0f;
    private const float BarWidth = 104.0f;
    private const float BarHeight = 10.0f;
    private const int IconSize = 24;
    private const int MaxGoal = 9999;

    private readonly WorkTask _task;
    private readonly Town _town;
    private readonly IReadOnlyList<ItemDefinition> _outputs;
    private readonly TextureRect _icon = Widgets.Icon(null, IconSize);
    private readonly ProgressBar _bar = new() { ShowPercentage = false, CustomMinimumSize = new Vector2(BarWidth, BarHeight), SizeFlagsVertical = SizeFlags.ShrinkCenter };
    private readonly Label _stock = Widgets.Text().Expand();
    private readonly SpinBox _goal;
    private readonly Label _made = CreateNumber();
    private readonly Label _used = CreateNumber();

    /// <summary>Whether the player wants these goods or the town made or used some.</summary>
    public bool IsInUse => _town.Goals.GetGoal(_task) > 0 || _town.Problems.CountMade(_task) > 0 || _town.Problems.CountUsed(_task) > 0;

    public GoodRow(WorkTask task, Town town, ItemCatalog items)
    {
        _task = task;
        _town = town;
        _outputs = task.OutputItemIds.Select(items.Get).ToList();
        CustomMinimumSize = new Vector2(0.0f, Height);
        MouseFilter = MouseFilterEnum.Pass;
        _goal = new SpinBox
        {
            MaxValue = MaxGoal,
            CustomArrowStep = task.GoalStep,
            UpdateOnTextChanged = true,
            SizeFlagsVertical = SizeFlags.ShrinkCenter,
            TooltipText = "How many to keep in the chests",
            Visible = false,
        };
        _goal.ValueChanged += goal =>
        {
            town.Goals.SetGoal(task, (int)goal);
            Refresh();
        };
        Label name = Widgets.Text(task.Name).Expand();
        name.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
        HBoxContainer stock = new HBoxContainer().Row(_bar, _stock, _goal);
        stock.CustomMinimumSize = new Vector2(StockWidth, 0.0f);
        this.Row(_icon, name, stock, _made, _used);
    }

    /// <summary>Shows the field of the goal while the mouse is on the row or the player types in it.</summary>
    public override void _Process(double delta)
    {
        bool isPointedAt = IsVisibleInTree() && (_goal.GetLineEdit().HasFocus() || new Rect2(Vector2.Zero, Size).HasPoint(GetLocalMousePosition()));
        if (isPointedAt != _goal.Visible)
        {
            _goal.Visible = isPointedAt;
            ShowStock();
        }
    }

    public void Refresh()
    {
        _goal.Value = _town.Goals.GetGoal(_task);
        // The icons of blocks are only ready a moment after the game starts, so set the icon at each refresh.
        _icon.Texture = _outputs[0].Icon;
        TooltipText = _task.DescribeTime(_town.Goals.IsRecipeUnlocked);
        ShowStock();
        int made = _town.Problems.CountMade(_task);
        int used = _town.Problems.CountUsed(_task);
        _made.Text = made > 0 || used > 0 ? $"{made}" : "";
        _used.Text = made > 0 || used > 0 ? $"{used}" : "";
        _used.AddThemeColorOverride("font_color", used > made ? Widgets.Bad : Colors.White);
    }

    private void ShowStock()
    {
        int goal = _town.Goals.GetGoal(_task);
        int stock = _town.Goals.CountStock(_task);
        _bar.MaxValue = Mathf.Max(goal, 1);
        _bar.Value = goal > 0 ? stock : 0;
        bool hasRunOut = _town.Problems.HasRunOut(_task);
        string wanted = _goal.Visible ? "/" : goal > 0 ? $"/ {goal}" : ", no goal";
        _stock.Text = hasRunOut && !_goal.Visible ? "None left" : $"{stock} {wanted}".Replace(" ,", ",");
        _stock.AddThemeColorOverride("font_color", hasRunOut ? Widgets.Bad : goal > 0 ? Colors.White : Widgets.Muted);
    }

    private static Label CreateNumber()
    {
        Label label = Widgets.Text();
        label.CustomMinimumSize = new Vector2(NumberWidth, 0.0f);
        label.HorizontalAlignment = HorizontalAlignment.Right;
        return label;
    }
}
