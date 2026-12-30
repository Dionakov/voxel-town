using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>Shows one villager in the PeopleTab.</summary>
public partial class PersonRow : HBoxContainer
{
    private const float BarWidth = 90.0f;
    private const int FaceSize = 40;

    private readonly Villager _villager;
    private readonly Label _status = Widgets.Paragraph("", Widgets.SmallFontSize);
    private readonly Label _home = Widgets.Text("", Widgets.SmallFontSize);
    private readonly NeedBar _food = new("Food", BarWidth);
    private readonly NeedBar _rest = new("Rest", BarWidth);
    private readonly JobMenu _job;

    public PersonRow(Villager villager, StockGoals goals, Crews crews, Workforce workforce, Action showDetails)
    {
        _villager = villager;
        _job = new JobMenu(villager.Worker, goals, crews, workforce);
        VBoxContainer texts = new();
        texts.AddThemeConstantOverride("separation", 0);
        texts.AddChild(Widgets.Text(villager.Person.Name));
        texts.AddChild(_status);
        this.Row(Widgets.Icon(Wardrobe.LoadFace(villager.Person), FaceSize), texts.Expand(), _home, _food, _rest, _job, Widgets.Button("Details", showDetails));
    }

    /// <param name="duties">The result of Priorities.ListDuties().</param>
    public void Refresh(Priorities priorities, IReadOnlyList<Duty> duties)
    {
        Worker worker = _villager.Worker;
        _status.Text = worker.Status + DescribeNext(worker, priorities.ListFor(worker, duties));
        _status.AddThemeColorOverride("font_color", worker.IsBusy || worker.Job == Jobs.None ? Widgets.Muted : Widgets.Idle);
        ShowHome();
        _food.Update(worker.Needs.Food);
        _rest.Update(worker.Needs.Rest);
        _job.Update();
    }

    private void ShowHome()
    {
        bool hasHome = _villager.Bed != null;
        _home.Text = hasHome ? _villager.Worker.Happiness is Happiness happiness ? HappinessView.DescribePoints(happiness) : "" : "No home";
        _home.AddThemeColorOverride("font_color", hasHome ? Widgets.Muted : Widgets.Bad);
    }

    /// <summary>Describes the next duty of the villager. Empty if they will continue with the same one.</summary>
    private static string DescribeNext(Worker worker, IReadOnlyList<Duty> duties)
    {
        Duty? next = duties.FirstOrDefault(duty => duty.IsToDo && !worker.Obstacles.ContainsKey(duty.Id));
        return worker.DutyId == null || next == null || next.Id == worker.DutyId ? "" : $". Next: {next.Name.ToLower()}";
    }
}
