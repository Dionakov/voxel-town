using Godot;

namespace VoxelTown;

/// <summary>A person who can fight and be hurt: a villager or the player.</summary>
public interface IFighter
{
    /// <summary>The point on the ground between the feet.</summary>
    Vector3 Position { get; }
    Health Health { get; }
}
