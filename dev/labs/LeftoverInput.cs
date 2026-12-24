using Godot;

namespace VoxelTown;

/// <summary>
/// Counts the clicks and wheel turns that no screen handled, for tests. In the game,
/// the player would receive them.
/// </summary>
public partial class LeftoverInput : Node
{
    public int Count { get; private set; }

    public override void _UnhandledInput(InputEvent @event)
    {
        if (@event is InputEventMouseButton { Pressed: true })
        {
            Count++;
        }
    }
}
