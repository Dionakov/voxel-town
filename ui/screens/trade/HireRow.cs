using System;
using Godot;

namespace VoxelTown;

/// <summary>Shows one person for hire, what is special about them, and why they can't be hired yet.</summary>
public partial class HireRow : PanelContainer
{
    private const int FaceSize = 72;

    private readonly Person _person;
    private readonly Recruiter _recruiter;
    private readonly Label _refusal = Widgets.Text(fontSize: Widgets.SmallFontSize, color: Widgets.Bad);
    private readonly Button _hire;

    public HireRow(Person person, Recruiter recruiter, Action hire)
    {
        _person = person;
        _recruiter = recruiter;
        Trait trait = recruiter.GetTrait(person);
        ThemeTypeVariation = "Card";
        _hire = Widgets.Button("", hire);
        AddChild(new HBoxContainer().Row(
            Widgets.Icon(VillagerSkins.LoadFace(person), FaceSize),
            new VBoxContainer().Row(
                new HBoxContainer().Row(Widgets.Text(person.Name).Expand(), Widgets.Text(trait.Name, Widgets.SmallFontSize, Widgets.Muted)),
                Widgets.Paragraph(trait.Description, Widgets.SmallFontSize, Widgets.Muted),
                new HBoxContainer().Row(_refusal.Expand(), _hire)).Expand()));
    }

    public void Refresh()
    {
        string? refusal = _recruiter.ExplainRefusal(_person);
        _refusal.Text = refusal ?? "";
        _hire.Text = $"Hire for {Widgets.FormatToxels(_recruiter.GetPrice(_person))}";
        _hire.Disabled = refusal != null;
    }
}
