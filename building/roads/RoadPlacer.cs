using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>Plans a road from click to click. Each click goes on from where the last one ended.</summary>
/// <param name="aim">How the player points at the ground.</param>
public partial class RoadPlacer(World world, Aim aim, Towns towns) : Node3D
{
    /// <summary>What the player can do now, or what is wrong. Null when no road is being drawn.</summary>
    public event Action<string?>? HintChanged;

    private readonly RoadPlanner _planner = new(world, WalkGrid.Over(world));
    /// <summary>Shows where the road goes on from.</summary>
    private readonly MeshInstance3D _marker = new() { Visible = false };
    private bool _isDrawing;
    /// <summary>The ground there. Null before the first click.</summary>
    private Vector3I? _end;

    private static string StopHint => $"{KeyNames.Get("break_block")}: stop";

    public override void _Ready()
    {
        _marker.Mesh = GhostMesher.MeshBlocks(new Dictionary<Vector3I, BlockType> { [Vector3I.Zero] = BlockRegistry.GetByKey(RoadPlanner.PavingKey) });
        AddChild(_marker);
    }

    public void Start()
    {
        _isDrawing = true;
        MoveEnd(null);
        Say("Where does the road start?");
    }

    public void Stop()
    {
        if (!_isDrawing)
            return;
        _isDrawing = false;
        MoveEnd(null);
        HintChanged?.Invoke(null);
    }

    public override void _PhysicsProcess(double _delta)
    {
        if (!_isDrawing || !aim.CanAct())
            return;
        if (Input.IsActionJustPressed(InputActions.BreakBlock))
        {
            Stop();
        }
        else if (Input.IsActionJustPressed(InputActions.PlaceBlock))
        {
            Click(aim.FindGround(world));
        }
    }

    private void Click(Vector3I? ground)
    {
        if (ground is not Vector3I next)
        {
            Say("Choose a place on the ground.");
        }
        else if (_end is not Vector3I from)
        {
            MoveEnd(next);
            Say("Where does it go?");
        }
        else if (_planner.Plan(from, next, towns.All.SelectMany(town => town.Sites.All).ToList()) is IReadOnlyList<ConstructionSite> road)
        {
            foreach (ConstructionSite part in road)
            {
                towns.FindAt(part.Center).Sites.Add(part);
            }
            MoveEnd(next);
            Say($"{road.Sum(part => part.Design.CountBlocks().Values.Sum())} blocks of paving to lay. Where does it go next?");
        }
        else
        {
            Say("No way for a road there: it can't cross water or climb more than 1 block at a time. Try a closer place.");
        }
    }

    private void MoveEnd(Vector3I? ground)
    {
        _end = ground;
        _marker.Visible = ground != null;
        _marker.Position = ground ?? Vector3I.Zero;
    }

    private void Say(string hint) => HintChanged?.Invoke($"{hint}  -  {KeyNames.Get("place_block")}: choose  -  {StopHint}");
}
