using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>
/// Lets the player draw a road or rails with clicks: where it starts, where it goes, then once more to confirm what is
/// shown. The next part starts where the last one ended.
/// </summary>
/// <param name="aim">How the player points at the ground.</param>
public partial class RoadPlacer(World world, Aim aim, Town town) : Node3D
{
    /// <summary>Raised with a text about what the player can do or what is wrong. Null when the drawing ends.</summary>
    public event Action<string?>? HintChanged;

    private readonly WalkGrid _grid = WalkGrid.Over(world);
    /// <summary>Shows where the next part of the road will start.</summary>
    private readonly MeshInstance3D _marker = new() { Visible = false };
    /// <summary>Shows the blocks of the road to confirm.</summary>
    private readonly MeshInstance3D _ghost = new();
    /// <summary>The road to confirm and the ground where it ends. Null while there is none.</summary>
    private (Vector3I To, IReadOnlyList<ConstructionSite> Parts)? _planned;
    /// <summary>Null while the player isn't drawing a road.</summary>
    private RoadKind? _kind;
    /// <summary>The ground at the end of the last part. Null before the first click.</summary>
    private Vector3I? _end;

    public override void _Ready()
    {
        AddChild(_marker);
        AddChild(_ghost);
    }

    public void Start(RoadKind kind)
    {
        _kind = kind;
        Show(null);
        _marker.Mesh = GhostMesher.MeshBlocks(new Dictionary<Vector3I, BlockType> { [(kind.Height + 1) * Vector3I.Up] = kind.Block });
        MoveEnd(null);
        Say(kind == RoadKind.Railway ? "Where do the rails start? Choose a minecart or a chest" : "Where does the road start?");
    }

    public void Stop()
    {
        if (_kind == null)
            return;
        _kind = null;
        Show(null);
        MoveEnd(null);
        HintChanged?.Invoke(null);
    }

    public override void _PhysicsProcess(double delta)
    {
        if (_kind == null || !aim.CanAct())
            return;
        if (Input.IsActionJustPressed(InputActions.BreakBlock))
        {
            GoBack();
        }
        else if (Input.IsActionJustPressed(InputActions.PlaceBlock))
        {
            Click(_kind, aim.FindGround(world));
        }
        else if (Input.IsActionJustPressed(InputActions.RaiseDesign))
        {
            ChangeWidth(_kind, _kind.Width + 1);
        }
        else if (Input.IsActionJustPressed(InputActions.LowerDesign))
        {
            ChangeWidth(_kind, _kind.Width - 1);
        }
    }

    /// <summary>Drops the road to confirm, or stops drawing if there is none.</summary>
    private void GoBack()
    {
        if (_planned == null)
        {
            Stop();
            return;
        }
        Show(null);
        Say("Where does it go?");
    }

    private void ChangeWidth(RoadKind kind, int width)
    {
        if (width < 1 || width > kind.MaxWidth)
            return;
        _kind = kind with { Width = width };
        if (_end is Vector3I from && _planned is var (to, _))
        {
            Plan(_kind, from, to);
        }
        else
        {
            Say(_end == null ? "Where does the road start?" : "Where does it go?");
        }
    }

    private void Click(RoadKind kind, Vector3I? ground)
    {
        if (_planned is var (to, parts))
        {
            foreach (ConstructionSite part in parts)
            {
                town.Sites.Add(part);
            }
            Show(null);
            MoveEnd(to);
            Say("Where next?");
        }
        else if (ground is not Vector3I next)
        {
            Say("Choose a place on the ground.");
        }
        else if (_end is not Vector3I from)
        {
            MoveEnd(next);
            Say(kind == RoadKind.Railway ? "Where do they go? Choose another chest" : "Where does it go?");
        }
        else
        {
            Plan(kind, from, next);
        }
    }

    private void Plan(RoadKind kind, Vector3I from, Vector3I to)
    {
        IReadOnlyList<ConstructionSite>? road = new RoadPlanner(kind, world, _grid).Plan(from, to, town.Sites.All.ToList());
        Show(road == null ? null : (to, road));
        Say(road == null
            ? "No way there: it can't climb more than 1 block at a time, or go through what you built. Try a closer place."
            : $"{DescribeBlocks(road)}{DescribeDigging(road)}");
    }

    private void Show((Vector3I To, IReadOnlyList<ConstructionSite> Parts)? planned)
    {
        _planned = planned;
        Dictionary<Vector3I, BlockType> blocks = [];
        if (planned is var (to, parts))
        {
            _ghost.Position = to;
            foreach ((Vector3I cell, BlockType type) in parts.SelectMany(part => part.Cells))
            {
                blocks[cell - to] = type;
            }
        }
        _ghost.Mesh = GhostMesher.MeshBlocks(blocks);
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

    private void Say(string hint)
    {
        List<string> keys = [$"{KeyNames.Get("place_block")}: {(_planned == null ? "choose" : "confirm")}", $"{KeyNames.Get("break_block")}: {(_planned == null ? "stop" : "choose another place")}"];
        if (_kind is { MaxWidth: > 1 } kind)
        {
            keys.Add($"{KeyNames.Get("lower_design")} and {KeyNames.Get("raise_design")}: {Widgets.Count(kind.Width, "block")} wide");
        }
        HintChanged?.Invoke($"{hint}  -  {string.Join("  -  ", keys)}");
    }
}
