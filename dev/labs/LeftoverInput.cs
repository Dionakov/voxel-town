using Godot;

namespace VoxelTown;

/// <summary>For tests: counts the clicks and turns of the wheel that no screen took, which the game would get.</summary>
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
