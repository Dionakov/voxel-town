using Godot;

namespace VoxelTown;

/// <summary>One box of a block model. Coordinates go from 0 to 16, so one unit is a sixteenth of a block.</summary>
[Tool]
[GlobalClass]
public partial class ModelBox : Resource
{
    public const float UnitsPerBlock = 16.0f;

    [Export]
    public Vector3 From { get; set; }
    [Export]
    public Vector3 To { get; set; }
    [Export]
    public int TextureLayer { get; set; }
    /// <summary>Whether it is drawn as bright at night as during the day, such as a flame.</summary>
    [Export]
    public bool Glows { get; set; }
    [Export]
    public ModelPart Part { get; set; }

    public BoxShape Shape => new(From, To, TextureLayer, Glows);
}

/// <summary>
/// When a box is part of the model. The boxes for a side are designed for the side towards -z,
/// and turned for the other sides.
/// </summary>
public enum ModelPart
{
    Always,
    // On each side where the block connects to its neighbor, such as the rails of a fence.
    JoinedSide,
    // On each side where the block doesn't connect to its neighbor, such as the border of a carpet.
    OpenSide,
}
