using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>Shows one villager in the PeopleTab.</summary>
public partial class PersonRow : PanelContainer
{
    public const float HappinessWidth = 76.0f;
    public const float NeedWidth = 100.0f;
    private const int FaceSize = 32;
    private const int NeedSegments = 10;

    private readonly Villager _villager;
    private readonly Label _status = Widgets.Paragraph("", Widgets.SmallFontSize);
    private readonly Label _noBed = Widgets.Text("No bed", Widgets.SmallFontSize, Widgets.Bad);
    private readonly SegmentBar _happiness = CreateBar(Happiness.Max);
    private readonly SegmentBar _food = CreateBar(NeedSegments);
    private readonly SegmentBar _rest = CreateBar(NeedSegments);
    private readonly JobMenu _job;

    public PersonRow(Villager villager, StockGoals goals, Crews crews, Workforce workforce, Action showDetails)
    {
        _villager = villager;
        _job = new JobMenu(villager.Worker, goals, crews, workforce);
        ThemeTypeVariation = "TableRow";
        VBoxContainer texts = new() { Alignment = BoxContainer.AlignmentMode.Center };
        texts.AddThemeConstantOverride("separation", 0);
        texts.AddChild(Widgets.Text(villager.Person.Name));
        texts.AddChild(_status);
        AddChild(new HBoxContainer().Row(
            Widgets.Icon(Wardrobe.LoadFace(villager.Person), FaceSize),
            texts.Expand(),
            CreateCell(HappinessWidth, _noBed, _happiness),
            CreateCell(NeedWidth, _food),
            CreateCell(NeedWidth, _rest),
            _job,
            Widgets.Button("Show", showDetails)));
    }

    /// <param name="duties">The result of Priorities.ListDuties().</param>
    public void Refresh(Priorities priorities, IReadOnlyList<Duty> duties)
    {
        Worker worker = _villager.Worker;
        _status.Text = worker.StatusText + DescribeNext(worker, priorities.ListFor(worker, duties));
        _status.AddThemeColorOverride("font_color", worker.IsBusy || worker.Job == Jobs.None ? Widgets.Muted : Widgets.Idle);
        _noBed.Visible = _villager.Bed == null;
        _happiness.Visible = _villager.Bed != null && worker.Happiness != null;
        if (worker.Happiness is Happiness happiness)
        {
            Show(_happiness, (double)happiness.Points / Happiness.Max, LevelText.ForHappiness(happiness));
        }
        Show(_food, worker.Needs.Food / Needs.Max, LevelText.ForFood(worker.Needs));
        Show(_rest, worker.Needs.Rest / Needs.Max, LevelText.ForRest(worker.Needs));
        _job.Update();
    }

    private static void Show(SegmentBar bar, double share, LevelText text)
    {
        bar.Update(share, text.Color);
        bar.TooltipText = text.Text;
    }

    private static SegmentBar CreateBar(int segments) => new SegmentBar(segments) { MouseFilter = MouseFilterEnum.Pass }.Expand();

    private static HBoxContainer CreateCell(float width, params Control[] content)
    {
        HBoxContainer cell = new HBoxContainer().Row(content);
        cell.CustomMinimumSize = new Vector2(width, 0.0f);
        return cell;
    }

    /// <summary>Describes the next duty of the villager. Empty if they will continue with the same one.</summary>
    private static string DescribeNext(Worker worker, IReadOnlyList<Duty> duties)
    {
        Duty? next = duties.FirstOrDefault(duty => duty.IsToDo && !worker.Obstacles.ContainsKey(duty.Id));
        return worker.DutyId == null || next == null || next.Id == worker.DutyId ? "" : $", then {next.Name.ToLower()}";
    }
}
