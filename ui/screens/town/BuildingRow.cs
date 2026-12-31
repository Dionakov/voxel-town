using System;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>Shows one building in the BuildingsTab.</summary>
public partial class BuildingRow : PanelContainer
{
    private const float NameWidth = 170.0f;
    private const float DistanceWidth = 90.0f;

    private readonly Vector3I _position;
    private readonly BuildingInspector _buildings;
    private readonly Workshops _workshops;
    private readonly Recruiter _recruiter;
    private readonly Func<Vector3> _getPlayerPosition;
    private readonly BuildingType _type;
    private readonly TextureRect _symbol = Widgets.Symbol(Symbols.Home);
    private readonly Label _name = Widgets.Text();
    private readonly Label _state = Widgets.Paragraph("");
    private readonly Label _distance = Widgets.Text(color: Widgets.Muted);

    /// <param name="Problem">The symbol gets this color. Null if nothing is wrong.</param>
    private sealed record State(string Text, Color Color, Color? Problem = null);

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
        ThemeTypeVariation = "TableRow";
        _name.CustomMinimumSize = new Vector2(NameWidth, 0.0f);
        _distance.CustomMinimumSize = new Vector2(DistanceWidth, 0.0f);
        _distance.HorizontalAlignment = HorizontalAlignment.Right;
        AddChild(new HBoxContainer().Row(_symbol, _name, _state.Expand(), _distance, Widgets.Button("Show", () => showDetails(position, type.SpecialBlock))));
    }

    public void Refresh()
    {
        BuildingReport? report = _buildings.Inspect(_position, _type.SpecialBlock);
        State state = Describe(report);
        bool isHome = _type.SpecialBlock == Recruiter.BedKey;
        _name.Text = report?.Home is HomeReport home ? $"{home.Name} home" : _type.Name;
        _symbol.Texture = state.Problem != null ? Symbols.Warning : isHome ? Symbols.Home : Symbols.Job;
        _symbol.Modulate = state.Problem ?? Colors.White;
        _state.Text = state.Text;
        _state.AddThemeColorOverride("font_color", state.Color);
        _distance.Text = Widgets.FormatDistance(_getPlayerPosition().DistanceTo(_position));
    }

    private State Describe(BuildingReport? report)
    {
        string[] missing = report?.Rules.Where(rule => !rule.IsMet).Select(rule => rule.Text).ToArray() ?? [];
        if (missing.Length > 0)
            return new State($"Missing: {string.Join(", ", missing)}", Widgets.Bad, Widgets.Bad);
        if (_type.SpecialBlock == Recruiter.BedKey)
            return DescribeOwner();
        return _workshops.Inspect(_position, _type.SpecialBlock) is WorkshopState workshop
            ? workshop.Problem == null ? new State(string.Join("\n", workshop.Lines), Widgets.Muted) : new State(string.Join("\n", workshop.Lines), Widgets.Idle, Widgets.Idle)
            : new State("", Widgets.Muted);
    }

    private State DescribeOwner()
    {
        if (_recruiter.PlayerBed == _position)
            return new State("Yours", Widgets.Muted);
        return _recruiter.FindOwner(_position) is Villager owner ? new State(owner.Person.Name, Widgets.Muted) : new State("Free", Widgets.Good);
    }
}
