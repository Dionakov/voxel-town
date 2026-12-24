using Godot;

namespace VoxelTown;

/// <summary>What a ModelBox describes, as a plain value to compute with.</summary>
public readonly record struct BoxShape(Vector3 From, Vector3 To, int TextureLayer, bool Glows)
{
    public Vector3 Size => To - From;

    /// <summary>Around the middle of the block, like ModelVertex.Turn.</summary>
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

    /// <summary>Ends on that side where the other box does. The size becomes negative when nothing is left.</summary>
    public BoxShape CutLike(BoxShape other, Vector3I side)
    {
        Vector3 axis = side.Abs();
        return side == side.Abs()
            ? this with { To = To + axis * (other.To - To) }
            : this with { From = From + axis * (other.From - From) };
    }
}
