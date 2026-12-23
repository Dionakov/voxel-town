using System;
using Godot;

namespace VoxelTown;

/// <summary>One villager of the PeopleTab.</summary>
public partial class PersonRow : HBoxContainer
{
    private const float BarWidth = 90.0f;

    private readonly Villager _villager;
    private readonly Label _status = Widgets.Paragraph("", Widgets.SmallFontSize);
    private readonly Label _noHome = Widgets.Text("No home", Widgets.SmallFontSize, Widgets.Bad);
    private readonly NeedBar _food = new("Food", BarWidth);
    private readonly NeedBar _rest = new("Rest", BarWidth);
    private readonly JobMenu _job;

    public PersonRow(Villager villager, StockGoals goals, Crews crews, Action showDetails)
    {
        _villager = villager;
        _job = new JobMenu(villager.Worker, goals, crews);
        VBoxContainer texts = new();
        texts.AddThemeConstantOverride("separation", 0);
        texts.AddChild(Widgets.Text(villager.Person.Name));
        texts.AddChild(_status);
        this.Row(texts.Expand(), _noHome, _food, _rest, _job, Widgets.Button("Details", showDetails));
    }

    public void Refresh()
    {
        Worker worker = _villager.Worker;
        _status.Text = worker.Status;
        _status.AddThemeColorOverride("font_color", worker.IsBusy || worker.Job == Jobs.None ? Widgets.Muted : Widgets.Idle);
        _noHome.Visible = _villager.Bed == null;
        _food.Update(worker.Needs.Food);
        _rest.Update(worker.Needs.Rest);
        _job.Update();
    }
}
