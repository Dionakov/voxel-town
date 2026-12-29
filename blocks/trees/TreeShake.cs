using Godot;

namespace VoxelTown;

/// <summary>
/// Shakes one tree on the screen. Trees are part of the meshes of their chunks, so the shader moves
/// them: it moves the logs and leaves inside a box.
/// </summary>
public class TreeShake
{
    private const float MinSway = 0.02f;
    private const float MaxSway = 0.1f;
    /// <summary>In radians per second. The two directions differ, so that the tree doesn't sway along a line.</summary>
    private static readonly Vector2 SwaySpeed = new(47.0f, 39.0f);

    private Tree? _tree;
    private double _elapsedSeconds;

    /// <summary>Call it on each tick while the tree shakes.</summary>
    /// <param name="ratio">How much of the work is done, from 0 to 1. The tree shakes more and more.</param>
    public void Shake(Tree tree, double ratio, double delta)
    {
        if (tree != _tree)
        {
            _tree = tree;
            Aabb bounds = tree.Bounds;
            RenderingServer.GlobalShaderParameterSet("shaken_tree_start", bounds.Position);
            RenderingServer.GlobalShaderParameterSet("shaken_tree_end", bounds.End);
        }
        _elapsedSeconds += delta;
        Vector2 phase = SwaySpeed * (float)_elapsedSeconds;
        ShowOffset(new Vector2(Mathf.Sin(phase.X), Mathf.Sin(phase.Y)) * Mathf.Lerp(MinSway, MaxSway, (float)ratio));
    }

    public void Stop()
    {
        if (_tree == null)
            return;
        _tree = null;
        ShowOffset(Vector2.Zero);
    }

    private static void ShowOffset(Vector2 offset) => RenderingServer.GlobalShaderParameterSet("shaken_tree_offset", offset);
}
