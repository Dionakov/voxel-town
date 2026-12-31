using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>
/// Shows the town from above, to find a place, place designs and draw roads. The game continues while it is open.
/// </summary>
public partial class MapScreen : GameScreen
{
    /// <summary>How far above the player the camera is, in blocks. Anything higher isn't visible.</summary>
    private const float Height = 120.0f;
    private const float Depth = 300.0f;
    /// <summary>The smallest height of the view, in blocks from the top to the bottom of the window.</summary>
    private const float ClosestView = 20.0f;
    private const float WidestView = 240.0f;
    private const string ShowFootfallText = "Show footpaths";
    private const float FirstView = 70.0f;
    private const float ZoomStep = 1.15f;
    /// <summary>How fast the view moves, as a share of its size per second.</summary>
    private const float PanSpeed = 0.8f;

    private readonly DesignBook _designs;
    private readonly FarPlaces _farPlaces;
    private readonly DesignPlacer _placer;
    private readonly Func<Vector3> _getPlayerPosition;
    private readonly Camera3D _camera = new() { Projection = Camera3D.ProjectionType.Orthogonal, Size = FirstView, Far = Depth, RotationDegrees = new Vector3(-90.0f, 0.0f, 0.0f) };
    private readonly Label _title = Widgets.Title("Map");
    private readonly Label _hint = Widgets.Text();
    private readonly HBoxContainer _roadButtons = new();
    private readonly VBoxContainer _designButtons = new();
    private readonly MapFootfall _footfall;
    private readonly MapLabels _labels;
    private readonly Button _footfallButton;
    private readonly Aim _aim;
    private readonly RoadPlacer _roads;
    private Camera3D? _previousCamera;

    protected override string ToggleAction => "toggle_map";

    public MapScreen(Town town, DesignBook designs, FoundNodes foundNodes, FarPlaces farPlaces, DesignPlacer placer, Func<Aim, RoadPlacer> createRoadPlacer, Func<Vector3> getPlayerPosition)
    {
        _designs = designs;
        _farPlaces = farPlaces;
        _placer = placer;
        _getPlayerPosition = getPlayerPosition;
        _aim = new Aim(() => Visible, GetMouseRay, Depth);
        _roads = createRoadPlacer(_aim);
        AddChild(_roads);
        Hide();
        SetAnchorsPreset(LayoutPreset.FullRect);
        Theme = GD.Load<Theme>("res://ui/theme/game_theme.tres");
        AddChild(_camera);
        _roadButtons.Row(
            Widgets.Text("Draw", Widgets.SmallFontSize, Widgets.Muted),
            Widgets.Button("Road", () => DrawRoad(RoadKind.Paved)),
            Widgets.Button("Rails", () => DrawRoad(RoadKind.Railway)));
        _footfall = new MapFootfall(town, _camera) { Visible = false };
        _footfallButton = Widgets.Button(ShowFootfallText, ToggleFootfall);
        _roadButtons.AddChild(_footfallButton);
        AddChild(_footfall);
        _labels = new MapLabels(town, foundNodes, _camera, getPlayerPosition);
        AddChild(_labels);
        PanelContainer bar = new();
        bar.SetAnchorsAndOffsetsPreset(LayoutPreset.BottomWide, margin: 12);
        bar.GrowVertical = GrowDirection.Begin;
        bar.AddChild(new VBoxContainer().Row(
            new HBoxContainer().Row(_title, CreateLegend(town.Crews.Types).Expand(), CreateKeys(), Widgets.SymbolButton(Symbols.Close, "Close", Close)),
            _hint,
            _roadButtons,
            _designButtons));
        AddChild(bar);
        placer.HintChanged += ShowHint;
        placer.Placed += _ => ShowHint(null);
        _roads.HintChanged += ShowHint;
    }

    /// <summary>Says which color the people of each crew have.</summary>
    private static HBoxContainer CreateLegend(IReadOnlyList<CrewType> crews) =>
        new HBoxContainer().Row([.. crews.Select(crew => Widgets.Text(crew.Name, Widgets.SmallFontSize, crew.Color))]);

    private static HBoxContainer CreateKeys() => new HBoxContainer().Row(
        Widgets.KeyCaps("move_forward", "move_left", "move_back", "move_right"),
        Widgets.Text("Move", Widgets.SmallFontSize, Widgets.Muted),
        Widgets.KeyCaps("hotbar_next"),
        Widgets.Text("Zoom", Widgets.SmallFontSize, Widgets.Muted));

    protected override void OnOpened()
    {
        _previousCamera = GetViewport().GetCamera3D();
        _camera.GlobalPosition = _getPlayerPosition() + Height * Vector3.Up;
        _camera.Environment = MakeClearAir();
        _camera.MakeCurrent();
        _labels.FarPlaces = _farPlaces.List(WorldCoords.WorldToBlock(_getPlayerPosition()));
        ShowHint(null);
        ListDesigns();
    }

    private void ListDesigns()
    {
        _designButtons.Clear();
        foreach (IGrouping<string, BuildingDesign> category in _designs.ByCategory)
        {
            HFlowContainer row = new();
            row.AddChild(Widgets.Text(category.Key, Widgets.SmallFontSize, Widgets.Muted));
            foreach (BuildingDesign design in category)
            {
                row.AddChild(Widgets.Button(design.Name, () => PlaceDesign(design)));
            }
            _designButtons.AddChild(row);
        }
    }

    protected override void OnClosed()
    {
        _roads.Stop();
        _placer.Stop();
        _previousCamera?.MakeCurrent();
    }

    private void ToggleFootfall()
    {
        _footfall.Visible = !_footfall.Visible;
        _footfallButton.Text = _footfall.Visible ? "Hide footpaths" : ShowFootfallText;
        ShowHint(null);
    }

    private void DrawRoad(RoadKind kind)
    {
        _placer.Stop();
        _roads.Start(kind);
    }

    private void PlaceDesign(BuildingDesign design)
    {
        _roads.Stop();
        _placer.Start(design, _aim);
    }

    /// <summary>Copies the lighting of the game, but without the fog, which would hide everything from this height.</summary>
    private Godot.Environment? MakeClearAir()
    {
        Godot.Environment? air = (Godot.Environment?)_camera.GetWorld3D().Environment?.Duplicate();
        air?.FogEnabled = false;
        return air;
    }

    private void ShowHint(string? placing)
    {
        _hint.Text = placing ?? (_footfall.Visible ? "Red: walked most in the last day, a road helps most there. Blue: paved already." : "");
        _hint.Visible = _hint.Text != "";
    }

    public override void _GuiInput(InputEvent @event)
    {
        if (@event is not InputEventMouseButton { Pressed: true } click)
            return;
        float zoom = click.ButtonIndex switch
        {
            MouseButton.WheelUp => 1.0f / ZoomStep,
            MouseButton.WheelDown => ZoomStep,
            _ => 1.0f,
        };
        _camera.Size = Mathf.Clamp(_camera.Size * zoom, ClosestView, WidestView);
    }

    public override void _Process(double delta)
    {
        if (!Visible)
            return;
        Vector2 move = Input.GetVector(InputActions.MoveLeft, InputActions.MoveRight, InputActions.MoveForward, InputActions.MoveBack);
        _camera.GlobalPosition += _camera.Size * PanSpeed * (float)delta * new Vector3(move.X, 0.0f, move.Y);
    }

    private (Vector3 From, Vector3 Direction) GetMouseRay()
    {
        Vector2 mouse = GetViewport().GetMousePosition();
        return (_camera.ProjectRayOrigin(mouse), _camera.ProjectRayNormal(mouse));
    }
}
