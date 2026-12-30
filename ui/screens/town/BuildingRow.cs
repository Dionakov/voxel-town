using System;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>Shows one building in the BuildingsTab.</summary>
public partial class BuildingRow : HBoxContainer
{
    private readonly Vector3I _position;
    private readonly BuildingInspector _buildings;
    private readonly Workshops _workshops;
    private readonly Recruiter _recruiter;
    private readonly Func<Vector3> _getPlayerPosition;
    private readonly BuildingType _type;
    private readonly Label _state = Widgets.Paragraph("", Widgets.SmallFontSize);
    private readonly Label _distance = Widgets.Text(color: Widgets.Muted);

    public BuildingRow(
        Vector3I position,
        BuildingType type,
        BuildingInspector buildings,
        Workshops workshops,
        Recruiter recruiter,
        Func<Vector3> getPlayerPosition,
        Action<Vector3I, StringName> showDetails)
    {
        _position = position;
        _type = type;
        _buildings = buildings;
        _workshops = workshops;
        _recruiter = recruiter;
        _getPlayerPosition = getPlayerPosition;
        VBoxContainer texts = new();
        texts.AddThemeConstantOverride("separation", 0);
        texts.AddChild(Widgets.Text(type.Name));
        texts.AddChild(_state);
        this.Row(texts.Expand(), _distance, Widgets.Button("Details", () => showDetails(position, type.SpecialBlock)));
    }

    public void Refresh()
    {
        (_state.Text, Color color) = Describe();
        _state.AddThemeColorOverride("font_color", color);
        _distance.Text = $"{Widgets.FormatDistance(_getPlayerPosition().DistanceTo(_position))} away";
    }

    private (string Text, Color Color) Describe()
    {
        BuildingReport? report = _buildings.Inspect(_position, _type.SpecialBlock);
        string[] missing = report?.Rules.Where(rule => !rule.IsMet).Select(rule => rule.Text).ToArray() ?? [];
        if (missing.Length > 0)
            return ($"Missing: {string.Join(", ", missing)}", Widgets.Bad);
        if (_type.SpecialBlock != Recruiter.BedKey)
            return _workshops.Inspect(_position, _type.SpecialBlock) is WorkshopState state
                ? (string.Join("\n", state.Lines), state.Problem == null ? Widgets.Muted : Widgets.Idle)
                : ("Ready", Widgets.Muted);
        string level = report?.Home is HomeReport home ? $"{home.Name}. " : "";
        if (_recruiter.PlayerBed == _position)
            return ($"{level}Your own bed", Widgets.Muted);
        return _recruiter.FindOwner(_position) is Villager owner
            ? ($"{level}{owner.Person.Name} lives here", Widgets.Muted)
            : ($"{level}Free: somebody can move in", Widgets.Good);
    }
}
