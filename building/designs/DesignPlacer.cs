using System;
using Godot;

namespace VoxelTown;

/// <summary>Holds a see-through copy of a design in front of the player, who turns it, moves it and puts it down as a construction site.</summary>
public partial class DesignPlacer(World world, Player player, BlockInteractor interactor, Towns towns) : Node3D
{
    /// <summary>In blocks: farther than a hand reaches, to see the whole building.</summary>
    private const double AimDistance = 40.0;
    private static readonly Color Good = new(0.45f, 0.8f, 1.0f, 0.75f);
    private static readonly Color Bad = new(1.0f, 0.3f, 0.25f, 0.75f);

    /// <summary>What the player can do now, or what is wrong. Null when nothing is being placed.</summary>
    public event Action<string?>? HintChanged;
    public event Action<ConstructionSite>? Placed;

    private readonly MeshInstance3D _ghost = new() { Visible = false };
    private BuildingDesign? _design;
    private int _raise;
    private ConstructionSite? _aimed;
    private string? _problem;

    private static string CancelHint => $"{KeyNames.Get("break_block")}: cancel";

    public override void _Ready() => AddChild(_ghost);

    public void Start(BuildingDesign design)
    {
        _raise = 0;
        interactor.IsPaused = true;
        Hold(design);
    }

    public void Stop()
    {
        _design = null;
        _aimed = null;
        _ghost.Hide();
        interactor.IsPaused = false;
        HintChanged?.Invoke(null);
    }

    public override void _PhysicsProcess(double _delta)
    {
        if (_design == null || !player.CanAct())
            return;
        if (Input.IsActionJustPressed(InputActions.BreakBlock))
        {
            Stop();
            return;
        }
        HandleMoveKeys(_design);
        Aim(_design);
        if (Input.IsActionJustPressed(InputActions.PlaceBlock) && _aimed != null && _problem == null)
        {
            ConstructionSite site = _aimed;
            Stop();
            towns.FindAt(site.Origin).Sites.Add(site);
            Placed?.Invoke(site);
        }
    }

    private void HandleMoveKeys(BuildingDesign design)
    {
        if (Input.IsActionJustPressed("turn_design"))
        {
            Hold(design.Turn());
        }
        if (Input.IsActionJustPressed("raise_design"))
        {
            _raise += 1;
        }
        if (Input.IsActionJustPressed("lower_design"))
        {
            _raise -= 1;
        }
    }

    private void Hold(BuildingDesign design)
    {
        _design = design;
        _aimed = null;
        _ghost.Mesh = GhostMesher.MeshBlocks(design.Blocks);
    }

    private void Aim(BuildingDesign design)
    {
        Camera3D camera = player.Camera;
        VoxelRaycast.Hit? hit = VoxelRaycast.Raycast(camera.GlobalPosition, -camera.GlobalBasis.Z, AimDistance, world.IsSolid);
        ConstructionSite? aimed = hit is VoxelRaycast.Hit ground ? new ConstructionSite(FindOrigin(design, ground.Position), design) : null;
        if (aimed == _aimed)
            return;
        _aimed = aimed;
        _ghost.Visible = aimed != null;
        if (aimed == null)
        {
            HintChanged?.Invoke($"Aim at the ground  -  {CancelHint}");
            return;
        }
        _ghost.Position = aimed.Origin;
        _problem = towns.FindAt(aimed.Origin).Sites.ExplainProblem(aimed);
        _ghost.SetInstanceShaderParameter("tint", _problem == null ? Good : Bad);
        HintChanged?.Invoke($"{_problem ?? $"{KeyNames.Get("place_block")}: build here"}  -  {KeyNames.Get("turn_design")}: turn  -  {KeyNames.Get("raise_design")} and {KeyNames.Get("lower_design")}: height  -  {CancelHint}");
    }

    /// <summary>The middle of the building goes on the aimed block.</summary>
    private Vector3I FindOrigin(BuildingDesign design, Vector3I ground) =>
        ground + new Vector3I(-(design.Size.X / 2), 1 - design.Depth + _raise, -(design.Size.Z / 2));
}
