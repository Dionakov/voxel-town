using Godot;

namespace VoxelTown;

public record TreePlan(Vector3I Base, TreeSpecies Species, int TrunkHeight)
{
    public Vector2I Column => new(Base.X, Base.Z);
}
