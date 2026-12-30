using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>
/// Shows see-through copies of a design where the player aims. The player can turn, raise and lower them, then
/// place them as construction sites.
/// </summary>
public partial class DesignPlacer(World world, Aim playerAim, BlockInteractor interactor, Town town) : Node3D
{
    private static readonly Color Good = new(0.45f, 0.8f, 1.0f, 0.75f);
    private static readonly Color Bad = new(1.0f, 0.3f, 0.25f, 0.75f);

    /// <summary>Raised with a text about what the player can do or what is wrong. Null when the placing ends.</summary>
    public event Action<string?>? HintChanged;
    public event Action<IReadOnlyList<ConstructionSite>>? Placed;
    /// <summary>Raised when the placing starts, so that other tools stop using the mouse buttons.</summary>
    public event Action? Started;

    /// <summary>The see-through models, one for each copy. Those that aren't needed are hidden.</summary>
    private readonly List<MeshInstance3D> _ghosts = [];
    /// <summary>How the player points, if it isn't by looking. Null to use playerAim.</summary>
    private Aim? _otherAim;
    private BuildingDesign? _design;
    /// <summary>The plan to take down the original, when the player moves a building. Null when they place a new one.</summary>
    private ConstructionSite? _takesDown;
    private int _raise;
    private Vector3I? _ground;
    /// <summary>
    /// The ground where the player pressed the button. The copies fill the area from there to the current
    /// position. Null while the button is up.
    /// </summary>
    private Vector3I? _firstGround;
    /// <summary>The copies shown now that can be built.</summary>
    private IReadOnlyList<ConstructionSite> _possible = [];

    private Aim Aim => _otherAim ?? playerAim;

    private static string CancelHint => $"{KeyNames.Get("break_block")}: cancel";

    /// <param name="aim">How the player points at the place. Null to point by looking.</param>
    /// <param name="takesDown">The plan to take down the original once the copy is built, to move a building. Null for a new building.</param>
    public void Start(BuildingDesign design, Aim? aim = null, ConstructionSite? takesDown = null)
    {
        Started?.Invoke();
        _takesDown = takesDown;
        _otherAim = aim;
        _raise = 0;
        _firstGround = null;
        interactor.IsPaused = true;
        Hold(design);
    }

    public void Stop()
    {
        _design = null;
        _firstGround = null;
        Show([]);
        interactor.IsPaused = false;
        HintChanged?.Invoke(null);
    }

    public override void _PhysicsProcess(double delta)
    {
        if (_design == null || !Aim.CanAct())
            return;
        if (Input.IsActionJustPressed(InputActions.BreakBlock))
        {
            Stop();
            return;
        }
        HandleMoveKeys(_design);
        PointAt(_design, Aim.FindGround(world));
        if (Input.IsActionJustPressed(InputActions.PlaceBlock))
        {
            _firstGround = _ground;
        }
        else if (_firstGround != null && !Input.IsActionPressed(InputActions.PlaceBlock))
        {
            PlaceAll();
        }
    }

    private void PlaceAll()
    {
        IReadOnlyList<ConstructionSite> placed = _possible;
        _firstGround = null;
        if (placed.Count == 0)
        {
            Refresh(_design!);
            return;
        }
        Stop();
        foreach (ConstructionSite site in placed)
        {
            town.Sites.Add(site);
        }
        Placed?.Invoke(placed);
    }

    private void HandleMoveKeys(BuildingDesign design)
    {
        if (Input.IsActionJustPressed("turn"))
        {
            Hold(design.Turn());
        }
        if (Input.IsActionJustPressed("raise_design"))
        {
            Raise(design, 1);
        }
        if (Input.IsActionJustPressed("lower_design"))
        {
            Raise(design, -1);
        }
    }

    private void Raise(BuildingDesign design, int height)
    {
        _raise += height;
        Refresh(design);
    }

    private void Hold(BuildingDesign design)
    {
        _design = design;
        Mesh? mesh = GhostMesher.MeshBlocks(design.Blocks);
        foreach (MeshInstance3D ghost in _ghosts)
        {
            ghost.Mesh = mesh;
        }
        while (_ghosts.Count < DesignRows.MaxCopies)
        {
            MeshInstance3D ghost = new() { Mesh = mesh, Visible = false };
            _ghosts.Add(ghost);
            AddChild(ghost);
        }
        Refresh(design);
    }

    private void PointAt(BuildingDesign design, Vector3I? ground)
    {
        if (ground == _ground)
            return;
        _ground = ground;
        Refresh(design);
    }

    private void Refresh(BuildingDesign design)
    {
        if (_ground is not Vector3I ground)
        {
            Show([]);
            HintChanged?.Invoke($"Aim at the ground  -  {CancelHint}");
            return;
        }
        Vector3I firstCorner = _takesDown == null ? _firstGround ?? ground : ground;
        List<(ConstructionSite Site, string? Problem)> copies = DesignRows.ListGrounds(world, firstCorner, ground, design.Size)
            .Select(place => new ConstructionSite(FindOrigin(design, place), design, _takesDown))
            .Select(site => (site, town.Sites.ExplainProblem(site)))
            .ToList();
        Show(copies);
        HintChanged?.Invoke($"{Describe(copies)}\n{KeyNames.Get("turn")}: turn  -  {KeyNames.Get("raise_design")} and {KeyNames.Get("lower_design")}: height  -  {CancelHint}");
    }

    private string Describe(List<(ConstructionSite Site, string? Problem)> copies)
    {
        if (_firstGround != null && copies.Count > 1)
            return $"Let go to build {_possible.Count} of {copies.Count}";
        if (copies.Select(copy => copy.Problem).FirstOrDefault() is string problem)
            return problem;
        string hint = $"{KeyNames.Get("place_block")}: {(_takesDown == null ? "build here, drag for several" : "move it here")}";
        return copies.All(copy => BuildWork.IsChestNear(town.Chests, copy.Site))
            ? $"{hint}{DescribeHomeLife(copies[0].Site)}"
            : $"{hint}. Builders will wait for a chest {TownWork.WorkDistance} blocks or less from here{DescribeHomeLife(copies[0].Site)}";
    }

    /// <summary>What the people of a home will think of the place, in lines of its own. Empty for another building.</summary>
    private string DescribeHomeLife(ConstructionSite site)
    {
        if (site.Design.SpecialBlock != Recruiter.BedKey)
            return "";
        // Those who move with the home aren't their own neighbors.
        HashSet<Vector3I> movingCells = _takesDown?.Cells.Select(cell => cell.Key).ToHashSet() ?? [];
        Surroundings around = town.HomeLife.LookAround(site.Center, movingCells);
        return $"\n{around.DescribeNeighbors()}\n{around.DescribeNoise()}";
    }

    private void Show(IReadOnlyList<(ConstructionSite Site, string? Problem)> copies)
    {
        _possible = copies.Where(copy => copy.Problem == null).Select(copy => copy.Site).ToList();
        for (int index = 0; index < _ghosts.Count; index++)
        {
            _ghosts[index].Visible = index < copies.Count;
            if (index < copies.Count)
            {
                _ghosts[index].Position = copies[index].Site.Origin;
                _ghosts[index].SetInstanceShaderParameter("tint", copies[index].Problem == null ? Good : Bad);
            }
        }
    }

    /// <summary>The lowest corner of the design when its middle is on that ground.</summary>
    private Vector3I FindOrigin(BuildingDesign design, Vector3I ground) =>
        ground + new Vector3I(-(design.Size.X / 2), 1 - design.Depth + _raise, -(design.Size.Z / 2));
}
