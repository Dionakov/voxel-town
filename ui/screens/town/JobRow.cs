using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>
/// Shows one job in the WorkTab: who does it, its goods, and how these people spend their time. Goods without a goal are folded.
/// </summary>
public partial class JobRow : PanelContainer
{
    public const float JobWidth = 124.0f;
    public const float PeopleWidth = 156.0f;
    public const float TimeWidth = 180.0f;
    private const int FaceSize = 24;
    private const int ShownFaces = 2;
    /// <summary>A warning appears when the villagers lose at least this share of their time.</summary>
    private const double TooMuch = 0.5;

    private readonly string _job;
    private readonly Workforce _workforce;
    private readonly Action<Villager> _showVillager;
    private readonly Action _onStaffChanged;
    private readonly Button _order;
    private readonly HBoxContainer _faces = new();
    private readonly Label _others = Widgets.Text(fontSize: Widgets.SmallFontSize, color: Widgets.Muted);
    private readonly Button _remove;
    private readonly Button _add;
    private readonly IReadOnlyList<GoodRow> _goods;
    private readonly Button _more;
    private readonly TimeUseBar _timeUse = new(hasTexts: false);
    private readonly TextureRect _slow = Widgets.Symbol(Symbols.Warning, Widgets.Idle);
    private IReadOnlyList<Villager> _shownPeople = [];
    private bool _showsAll;

    /// <param name="goodsText">Shown for a job that doesn't make any goods.</param>
    /// <param name="showOrder">Opens the screen that changes what comes first in this job.</param>
    /// <param name="onStaffChanged">Called after someone got or lost the job, because the other rows must be updated too.</param>
    public JobRow(
        string job,
        string goodsText,
        Town town,
        Workforce workforce,
        ItemCatalog items,
        Action showOrder,
        Action<Villager> showVillager,
        Action onStaffChanged)
    {
        _job = job;
        _workforce = workforce;
        _showVillager = showVillager;
        _onStaffChanged = onStaffChanged;
        ThemeTypeVariation = "TableRow";
        _order = Widgets.SymbolButton(Symbols.Order, "", showOrder);
        _remove = Widgets.Button("−", () => Change(() => workforce.Remove(job)));
        _add = Widgets.Button("+", () => Change(() => workforce.Add(job)));
        _goods = town.Goals.Tasks.Where(task => task.Job == job).Select(task => new GoodRow(task, town, items)).ToList();
        _more = Widgets.Button("", ToggleAll);
        _more.Flat = true;
        _more.AddThemeColorOverride("font_color", Widgets.Muted);
        _more.SizeFlagsHorizontal = SizeFlags.ShrinkBegin;
        _slow.MouseFilter = MouseFilterEnum.Stop;

        Label name = Widgets.Text(job).Expand();
        name.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
        HBoxContainer people = new HBoxContainer().Row(_faces, _others.Expand(), _remove, _add);
        people.CustomMinimumSize = new Vector2(PeopleWidth, 0.0f);
        HBoxContainer title = new HBoxContainer().Row(name, _order);
        title.CustomMinimumSize = new Vector2(JobWidth, 0.0f);
        VBoxContainer goods = new();
        goods.AddThemeConstantOverride("separation", 0);
        goods.Alignment = BoxContainer.AlignmentMode.Center;
        if (_goods.Count == 0)
        {
            goods.AddChild(Widgets.Text(goodsText, color: Widgets.Muted));
        }
        foreach (GoodRow good in _goods)
        {
            goods.AddChild(good);
        }
        goods.AddChild(_more);
        HBoxContainer time = new HBoxContainer().Row(_timeUse.Expand(), _slow);
        _timeUse.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        time.CustomMinimumSize = new Vector2(TimeWidth, GoodRow.Height);
        foreach (Control cell in new Control[] { title, people, time })
        {
            cell.CustomMinimumSize = new Vector2(cell.CustomMinimumSize.X, GoodRow.Height);
            cell.SizeFlagsVertical = SizeFlags.ShrinkBegin;
        }
        AddChild(new HBoxContainer().Row(title, people, goods.Expand(), time));
    }

    public override bool _CanDropData(Vector2 atPosition, Variant data) => data.AsGodotObject() is FaceButton;

    public override void _DropData(Vector2 atPosition, Variant data)
    {
        if (data.AsGodotObject() is FaceButton face)
        {
            Change(() => face.MoveTo(_job));
        }
    }

    /// <param name="duties">The duties of this job, from the first priority to the last.</param>
    public void Refresh(IReadOnlyList<Duty> duties)
    {
        _order.Visible = duties.Count(duty => duty.Wanted > 0) > 1;
        _order.TooltipText = $"What comes first\n{string.Join('\n', duties.Where(duty => duty.IsToDo).Select((duty, index) => $"{index + 1}. {duty.Name}"))}";
        ShowPeople();
        ShowGoods();
        ShowTime();
    }

    private void ShowPeople()
    {
        IReadOnlyList<Villager> people = _workforce.List(_job);
        _remove.Disabled = people.Count == 0;
        _add.Disabled = _workforce.Count(Jobs.None) == 0;
        _add.TooltipText = _add.Disabled ? "Everybody has a job. Drag a face here from another job." : "";
        _others.Text = people.Count > ShownFaces ? $"+{people.Count - ShownFaces}" : "";
        _others.TooltipText = string.Join('\n', people.Skip(ShownFaces).Select(villager => villager.NameWithTitle));
        if (people.SequenceEqual(_shownPeople))
            return;
        _shownPeople = people;
        _faces.Clear();
        foreach (Villager villager in people.Take(ShownFaces))
        {
            _faces.AddChild(new FaceButton(villager, _job, FaceSize, _showVillager));
        }
    }

    private void ShowGoods()
    {
        foreach (GoodRow good in _goods)
        {
            good.Refresh();
            good.Visible = _showsAll || _goods.Count == 1 || good.IsInUse;
        }
        int hidden = _goods.Count(good => !good.Visible);
        _more.Visible = hidden > 0 || (_showsAll && _goods.Any(good => !good.IsInUse) && _goods.Count > 1);
        _more.Text = _showsAll ? "Show less" : hidden == _goods.Count ? $"{hidden} goods, no goal set" : $"{hidden} more goods, no goal set";
    }

    private void ShowTime()
    {
        TimeUse use = _workforce.SumTimeUse(_job);
        _timeUse.Update(use);
        string advice = "";
        if (use.GetShare(Activity.Waiting) >= TooMuch && _workforce.FindReasonToWait(_job) is string reason)
        {
            advice = $"They wait: {reason}";
        }
        else if (use.GetShare(Activity.OnTheWay) >= TooMuch)
        {
            advice = "They walk a lot. A chest or a workplace closer by, a road or a cart helps.";
        }
        _slow.Visible = _timeUse.Visible && advice != "";
        _slow.TooltipText = advice;
    }

    private void ToggleAll()
    {
        _showsAll = !_showsAll;
        ShowGoods();
    }

    private void Change(Action change)
    {
        change();
        _onStaffChanged();
    }
}
