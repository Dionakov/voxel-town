using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>
/// Lets the player draw a road or rails with clicks. Each click adds a part, starting where the last one ended.
/// </summary>
/// <param name="aim">How the player points at the ground.</param>
public partial class RoadPlacer(World world, Aim aim, Towns towns) : Node3D
{
    /// <summary>Raised with a text about what the player can do or what is wrong. Null when the drawing ends.</summary>
    public event Action<string?>? HintChanged;

    private readonly WalkGrid _grid = WalkGrid.Over(world);
    /// <summary>Shows where the next part of the road will start.</summary>
    private readonly MeshInstance3D _marker = new() { Visible = false };
    /// <summary>Null while the player isn't drawing a road.</summary>
    private RoadKind? _kind;
    /// <summary>The ground at the end of the last part. Null before the first click.</summary>
    private Vector3I? _end;

    private static string StopHint => $"{KeyNames.Get("break_block")}: stop";

    public override void _Ready() => AddChild(_marker);

    public void Start(RoadKind kind)
    {
        _kind = kind;
        _marker.Mesh = GhostMesher.MeshBlocks(new Dictionary<Vector3I, BlockType> { [(kind.Height + 1) * Vector3I.Up] = kind.Block });
        MoveEnd(null);
        Say(kind == RoadKind.Railway ? "Where do the rails start? Choose a minecart or a chest" : "Where does the road start?");
    }

    public void Stop()
    {
        if (_kind == null)
            return;
        _kind = null;
        MoveEnd(null);
        HintChanged?.Invoke(null);
    }

    public override void _PhysicsProcess(double _delta)
    {
        if (_kind == null || !aim.CanAct())
            return;
        if (Input.IsActionJustPressed(InputActions.BreakBlock))
        {
            Stop();
        }
        else if (Input.IsActionJustPressed(InputActions.PlaceBlock))
        {
            Click(_kind, aim.FindGround(world));
        }
    }

    private void Click(RoadKind kind, Vector3I? ground)
    {
        if (ground is not Vector3I next)
        {
            Say("Choose a place on the ground.");
        }
        else if (_end is not Vector3I from)
        {
            MoveEnd(next);
            Say(kind == RoadKind.Railway ? "Where do they go? Choose another chest" : "Where does it go?");
        }
        else if (new RoadPlanner(kind, world, _grid).Plan(from, next, towns.All.SelectMany(town => town.Sites.All).ToList()) is IReadOnlyList<ConstructionSite> road)
        {
            foreach (ConstructionSite part in road)
            {
                towns.FindAt(part.Center).Sites.Add(part);
            }
            MoveEnd(next);
            Say($"{DescribeBlocks(road)}{DescribeDigging(road)}. Where next?");
        }
        else
        {
            Say("No way there: it can't climb more than 1 block at a time, or go through what you built. Try a closer place.");
        }
    }

    /// <summary>For example "To lay: 40 rails, 12 planks".</summary>
    private static string DescribeBlocks(IReadOnlyList<ConstructionSite> road)
    {
        List<string> blocks = road.SelectMany(part => part.Design.CountBlocks())
            .GroupBy(entry => entry.Key, entry => entry.Value)
            .Where(group => group.Key.Id != BlockId.Air)
            .Select(group => $"{group.Sum()} {group.Key.Name.ToLower()}")
            .ToList();
        return blocks.Count == 0 ? "It's all there already" : $"To lay: {string.Join(", ", blocks)}";
    }

    /// <summary>For example ", and 90 blocks to dig out of the hill".</summary>
    private string DescribeDigging(IReadOnlyList<ConstructionSite> road)
    {
        int count = road.SelectMany(part => part.Cells).Count(entry => entry.Value.Id == BlockId.Air && _grid.IsSolid(entry.Key));
        return count == 0 ? "" : $", and {count} blocks to dig out of the hill";
    }

    private void MoveEnd(Vector3I? ground)
    {
        _end = ground;
        _marker.Visible = ground != null;
        _marker.Position = ground ?? Vector3I.Zero;
    }

    private void Say(string hint) => HintChanged?.Invoke($"{hint}  -  {KeyNames.Get("place_block")}: choose  -  {StopHint}");
}
