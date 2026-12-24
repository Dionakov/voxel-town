using Godot;

namespace VoxelTown;

/// <summary>The same data as a ModelBox, as a plain value that is easy to compute with.</summary>
public readonly record struct BoxShape(Vector3 From, Vector3 To, int TextureLayer, bool Glows)
{
    public Vector3 Size => To - From;

    /// <summary>Turns the box around the middle of the block, in the same direction as ModelVertex.Turn().</summary>
    public BoxShape Turn(int turns)
    {
        BoxShape turned = this;
        for (int turn = 0; turn < turns; turn++)
        {
            (Vector3 from, Vector3 to) = (turned.From, turned.To);
            turned = turned with
            {
                From = new Vector3(ModelBox.UnitsPerBlock - to.Z, from.Y, from.X),
                To = new Vector3(ModelBox.UnitsPerBlock - from.Z, to.Y, to.X),
            };
        }
        return turned;
    }

    /// <summary>
    /// Moves one side of this box to where the same side of the other box is. The size
    /// becomes negative if nothing is left.
    /// </summary>
    public BoxShape CutLike(BoxShape other, Vector3I side)
    {
        Vector3 axis = side.Abs();
        return side == side.Abs()
            ? this with { To = To + axis * (other.To - To) }
            : this with { From = From + axis * (other.From - From) };
    }
}
