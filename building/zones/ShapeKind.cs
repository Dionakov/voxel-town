namespace VoxelTown;

/// <summary>A simple shape that builders raise without a saved design.</summary>
public enum ShapeKind
{
    // One layer.
    Floor,
    // The four sides of a rectangle, or a single wall if it is one block wide.
    Walls,
    // Levels that get smaller toward the top. See RoofShape.
    Roof,
}
