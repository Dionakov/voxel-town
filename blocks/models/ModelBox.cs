using Godot;

namespace VoxelTown;

/// <summary>One box of a block that isn't a cube. Corners go from 0 to 16: a sixteenth of a block each.</summary>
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
    /// <summary>Drawn as bright at night as by day, such as a flame.</summary>
    [Export]
    public bool Glows { get; set; }
    [Export]
    public ModelPart Part { get; set; }

    public BoxShape Shape => new(From, To, TextureLayer, Glows);
}

/// <summary>When a box is there. The parts of a side are made for the side towards -z, and turned to the others.</summary>
public enum ModelPart
{
    Always,
    // For each side where the block joins its neighbor: the rails of a fence.
    JoinedSide,
    // For each side where it doesn't: the border of a carpet.
    OpenSide,
}
