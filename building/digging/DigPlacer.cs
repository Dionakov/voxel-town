using System;
using Godot;

namespace VoxelTown;

/// <summary>Lets the player choose a zone to dig up, with a click on two of its corners.</summary>
public partial class DigPlacer(World world, Aim aim, BlockInteractor interactor, Town town) : Node3D
{
    /// <summary>Raised with a text about what the player can do. Null when the choosing ends.</summary>
    public event Action<string?>? HintChanged;
    /// <summary>Raised when the choosing starts, so that other tools stop using the mouse buttons.</summary>
    public event Action? Started;
    public event Action? Placed;

    private readonly DigPlan _plan = new(world, town.Sites);
    private readonly DigBox _box = new(showsThroughGround: true) { Visible = false };
    private bool _isActive;
    /// <summary>Null before the first click.</summary>
    private Vector3I? _firstCorner;
    /// <summary>See DigPlan.MakeBox().</summary>
    private int _height;

    public override void _Ready() => AddChild(_box);

    public void Start()
    {
        Started?.Invoke();
        _isActive = true;
        _firstCorner = null;
        _height = 0;
        interactor.IsPaused = true;
    }

    public void Stop()
    {
        if (!_isActive)
            return;
        _isActive = false;
        _box.Hide();
        interactor.IsPaused = false;
        HintChanged?.Invoke(null);
    }

    public override void _PhysicsProcess(double delta)
    {
        if (!_isActive || !aim.CanAct())
            return;
        if (Input.IsActionJustPressed(InputActions.BreakBlock))
        {
            Stop();
            return;
        }
        if (Input.IsActionJustPressed("raise_design"))
        {
            _height = Math.Min(_height + 1, DigPlan.MaxHeight);
        }
        if (Input.IsActionJustPressed("lower_design"))
        {
            _height = Math.Max(_height - 1, 1 - DigPlan.MaxHeight);
        }
        if (aim.FindGround(world) is Vector3I aimed)
        {
            PointAt(aimed);
        }
        else
        {
            _box.Hide();
            Say("Aim at the ground");
        }
    }

    private void PointAt(Vector3I aimed)
    {
        BlockBox box = DigPlan.MakeBox(_firstCorner ?? aimed, aimed, _height);
        _box.ShowBox(box);
        Say($"{box.Size.X} x {box.Size.Z} blocks, {box.Size.Y} {(_height > 0 ? "high" : "deep")}{DescribeChest(box)}\n"
            + $"{KeyNames.Get("place_block")}: {(_firstCorner == null ? "first corner" : "opposite corner, and start")}  -  "
            + $"{KeyNames.Get("raise_design")} and {KeyNames.Get("lower_design")}: higher or deeper");
        if (!Input.IsActionJustPressed(InputActions.PlaceBlock))
            return;
        if (_firstCorner == null)
        {
            _firstCorner = aimed;
        }
        else if (_plan.Plan(box) is ConstructionSite site)
        {
            Stop();
            town.Sites.Add(site);
            Placed?.Invoke();
        }
    }

    private string DescribeChest(BlockBox box) =>
        BuildWork.IsChestNear(town.Chests, box.First + box.Size / 2) ? "" : $". Builders will wait for a chest {TownWork.WorkDistance} blocks or less from here";

    private void Say(string hint) => HintChanged?.Invoke($"{hint}  -  {KeyNames.Get("break_block")}: cancel");
}
