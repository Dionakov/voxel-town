using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>Draws the rails. Each block of rail is drawn as one half-track towards each rail connected to it.</summary>
public partial class RailsView : Node3D
{
    /// <summary>In blocks.</summary>
    private const float VisibleDistance = 128.0f;

    private readonly Rails _rails;
    private readonly Dictionary<Vector3I, Node3D> _nodes = [];
    private readonly Mesh _track = BlockMesher.MeshBlock(BlockRegistry.GetByKey(Rails.BlockKey));

    public RailsView(Fixtures fixtures, Rails rails)
    {
        _rails = rails;
        foreach (Vector3I position in fixtures.Find(Rails.BlockKey))
        {
            Draw(position);
        }
        rails.Changed += OnRailChanged;
    }

    private void OnRailChanged(Vector3I position)
    {
        Draw(position);
        foreach (Vector3I neighbor in _rails.ListLinks(position))
        {
            Draw(neighbor);
        }
    }

    /// <summary>Draws the track at that position again, or removes it if the rail is gone.</summary>
    private void Draw(Vector3I position)
    {
        if (_nodes.Remove(position, out Node3D? previous))
        {
            previous.QueueFree();
        }
        if (!_rails.IsRail(position))
            return;
        Vector3 middle = _rails.GetMiddle(position);
        Node3D node = new() { Position = middle };
        foreach (Vector3I end in ListEnds(position))
        {
            node.AddChild(MakeHalfTrack(Rails.GetJoint(position, end) - middle));
        }
        _nodes[position] = node;
        AddChild(node);
    }

    /// <summary>
    /// The positions towards which this rail has a half-track. The last rail of a line has a second one, straight on.
    /// </summary>
    private List<Vector3I> ListEnds(Vector3I position)
    {
        List<Vector3I> links = _rails.ListLinks(position).DefaultIfEmpty(position + Vector3I.Back).ToList();
        return links is [Vector3I only] ? [only, (2 * position - only) with { Y = position.Y }] : links;
    }

    /// <param name="end">Where the half-track ends, relative to the middle of the track.</param>
    private MeshInstance3D MakeHalfTrack(Vector3 end)
    {
        Vector3 across = Vector3.Up.Cross(end).Normalized();
        return new MeshInstance3D
        {
            Mesh = _track,
            VisibilityRangeEnd = VisibleDistance,
            Transform = new Transform3D(new Basis(across, Vector3.Up, end), end / 2.0f + Vector3.Up / 2.0f),
        };
    }
}
