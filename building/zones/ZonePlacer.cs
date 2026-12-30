using System;
using Godot;

namespace VoxelTown;

/// <summary>Lets the player choose a zone to dig, to build in or to copy, with a click on two of its corners.</summary>
public partial class ZonePlacer(World world, Aim aim, BlockInteractor interactor, Town town) : Node3D
{
    /// <summary>Raised with a text about what the player can do. Null when the choosing ends.</summary>
    public event Action<string?>? HintChanged;
    /// <summary>Raised when the choosing starts, so that other tools stop using the mouse buttons.</summary>
    public event Action? Started;
    public event Action<ConstructionSite>? Placed;
    /// <summary>Raised with the blocks of the zone, for a plan that copies.</summary>
    public event Action<BuildingDesign>? Copied;

    /// <summary>How often to update what is shown while the player aims at the same place, because the town changes too.</summary>
    private const double UpdateSeconds = 0.25;

    private readonly ZoneBox _box = new(showsThroughGround: true) { Visible = false };
    /// <summary>Shows the blocks to build. A zone to dig has none, so it only has the box.</summary>
    private readonly MeshInstance3D _ghost = new() { Visible = false };
    private readonly Material _pickedMaterial = GD.Load<Material>("res://building/designs/picked_material.tres");
    /// <summary>Null while the player isn't choosing.</summary>
    private IZonePlan? _plan;
    /// <summary>Null before the first click.</summary>
    private Vector3I? _firstCorner;
    /// <summary>See IZonePlan.MakeBox().</summary>
    private int _height;
    private Vector3I? _aimed;
    private double _secondsToUpdate;
    /// <summary>What is shown now. Null if there is nothing to do there.</summary>
    private ConstructionSite? _site;

    public override void _Ready()
    {
        AddChild(_box);
        AddChild(_ghost);
    }

    public void Start(IZonePlan plan)
    {
        Started?.Invoke();
        _plan = plan;
        _firstCorner = null;
        _height = plan.StartHeight;
        _ghost.MaterialOverride = plan.IsCopying ? _pickedMaterial : null;
        _aimed = null;
        interactor.IsPaused = true;
    }

    public void Stop()
    {
        if (_plan == null)
            return;
        _plan = null;
        HideAll();
        interactor.IsPaused = false;
        HintChanged?.Invoke(null);
    }

    public override void _PhysicsProcess(double delta)
    {
        if (_plan is not IZonePlan plan || !aim.CanAct())
            return;
        if (Input.IsActionJustPressed(InputActions.BreakBlock))
        {
            Stop();
            return;
        }
        if (Input.IsActionJustPressed(InputActions.RaiseDesign))
        {
            _height = Math.Min(_height + 1, plan.MaxHeight);
            _secondsToUpdate = 0.0;
        }
        if (Input.IsActionJustPressed(InputActions.LowerDesign))
        {
            _height = Math.Max(_height - 1, plan.MinHeight);
            _secondsToUpdate = 0.0;
        }
        if (Input.IsActionJustPressed(InputActions.Turn))
        {
            plan.Turn();
            _secondsToUpdate = 0.0;
        }
        _secondsToUpdate -= delta;
        if (plan.Problem == null && aim.FindGround(world) is Vector3I aimed)
        {
            PointAt(plan, aimed);
        }
        else
        {
            HideAll();
            Say(plan.Problem ?? "Aim at the ground");
        }
    }

    private void PointAt(IZonePlan plan, Vector3I aimed)
    {
        if (aimed != _aimed || _secondsToUpdate <= 0.0)
        {
            _aimed = aimed;
            _secondsToUpdate = UpdateSeconds;
            ShowPlan(plan, plan.MakeBox(_firstCorner ?? aimed, aimed, _height));
        }
        if (!Input.IsActionJustPressed(InputActions.PlaceBlock))
            return;
        if (_firstCorner == null)
        {
            _firstCorner = aimed;
        }
        else if (_site is ConstructionSite site)
        {
            Stop();
            if (plan.IsCopying)
            {
                Copied?.Invoke(site.Design);
                return;
            }
            town.Sites.Add(site);
            Placed?.Invoke(site);
        }
    }

    private void ShowPlan(IZonePlan plan, BlockBox box)
    {
        _site = plan.Plan(box);
        _ghost.Mesh = _site == null ? null : GhostMesher.MeshBlocks(_site.Design.Blocks);
        _ghost.Position = _site?.Origin ?? box.First;
        _ghost.Show();
        if (_ghost.Mesh == null)
        {
            _box.ShowBox(box);
        }
        else
        {
            _box.Hide();
        }
        string turn = plan.TurnHint == "" ? "" : $"  -  {KeyNames.Get("turn")}: {plan.TurnHint}";
        string secondClick = plan.IsCopying ? "opposite corner, then place the copy" : "opposite corner, and start";
        Say($"{plan.Describe(box, _height)}{(plan.IsCopying ? "" : DescribeChest(box))}\n"
            + $"{KeyNames.Get("place_block")}: {(_firstCorner == null ? "first corner" : secondClick)}  -  "
            + $"{KeyNames.Get("raise_design")} and {KeyNames.Get("lower_design")}: {plan.HeightHint}{turn}");
    }

    private void HideAll()
    {
        _aimed = null;
        _site = null;
        _box.Hide();
        _ghost.Hide();
    }

    private string DescribeChest(BlockBox box) =>
        BuildWork.IsChestNear(town.Chests, box.First + box.Size / 2) ? "" : $". Builders will wait for a chest {TownWork.WorkDistance} blocks or less from here";

    private void Say(string hint) => HintChanged?.Invoke($"{hint}  -  {KeyNames.Get("break_block")}: cancel");
}
