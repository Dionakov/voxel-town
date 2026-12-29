using System;
using Godot;

namespace VoxelTown;

/// <summary>Lets the player choose a zone where builders have to dig or build, with a click on two of its corners.</summary>
public partial class ZonePlacer(World world, Aim aim, BlockInteractor interactor, Town town) : Node3D
{
    /// <summary>Raised with a text about what the player can do. Null when the choosing ends.</summary>
    public event Action<string?>? HintChanged;
    /// <summary>Raised when the choosing starts, so that other tools stop using the mouse buttons.</summary>
    public event Action? Started;
    public event Action<ConstructionSite>? Placed;

    private readonly ZoneBox _box = new(showsThroughGround: true) { Visible = false };
    /// <summary>Null while the player isn't choosing.</summary>
    private IZonePlan? _plan;
    /// <summary>Null before the first click.</summary>
    private Vector3I? _firstCorner;
    /// <summary>See IZonePlan.MakeBox().</summary>
    private int _height;

    public override void _Ready() => AddChild(_box);

    public void Start(IZonePlan plan)
    {
        Started?.Invoke();
        _plan = plan;
        _firstCorner = null;
        _height = plan.StartHeight;
        interactor.IsPaused = true;
    }

    public void Stop()
    {
        if (_plan == null)
            return;
        _plan = null;
        _box.Hide();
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
        if (Input.IsActionJustPressed("raise_design"))
        {
            _height = Math.Min(_height + 1, plan.MaxHeight);
        }
        if (Input.IsActionJustPressed("lower_design"))
        {
            _height = Math.Max(_height - 1, plan.MinHeight);
        }
        if (plan.Problem == null && aim.FindGround(world) is Vector3I aimed)
        {
            PointAt(plan, aimed);
        }
        else
        {
            _box.Hide();
            Say(plan.Problem ?? "Aim at the ground");
        }
    }

    private void PointAt(IZonePlan plan, Vector3I aimed)
    {
        BlockBox box = plan.MakeBox(_firstCorner ?? aimed, aimed, _height);
        _box.ShowBox(box);
        Say($"{plan.Describe(box, _height)}{DescribeChest(box)}\n"
            + $"{KeyNames.Get("place_block")}: {(_firstCorner == null ? "first corner" : "opposite corner, and start")}  -  "
            + $"{KeyNames.Get("raise_design")} and {KeyNames.Get("lower_design")}: higher or lower");
        if (!Input.IsActionJustPressed(InputActions.PlaceBlock))
            return;
        if (_firstCorner == null)
        {
            _firstCorner = aimed;
        }
        else if (plan.Plan(box) is ConstructionSite site)
        {
            Stop();
            town.Sites.Add(site);
            Placed?.Invoke(site);
        }
    }

    private string DescribeChest(BlockBox box) =>
        BuildWork.IsChestNear(town.Chests, box.First + box.Size / 2) ? "" : $". Builders will wait for a chest {TownWork.WorkDistance} blocks or less from here";

    private void Say(string hint) => HintChanged?.Invoke($"{hint}  -  {KeyNames.Get("break_block")}: cancel");
}
