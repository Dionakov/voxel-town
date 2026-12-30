using Godot;

namespace VoxelTown;

/// <summary>Work for builders that the player asks for by choosing two corners and a height.</summary>
public interface IZonePlan
{
    /// <summary>The longest side that the player can choose, in blocks.</summary>
    public const int MaxLength = 32;

    public int MinHeight { get; }
    public int MaxHeight { get; }
    public int StartHeight { get; }

    /// <summary>What the keys for the height do.</summary>
    public string HeightHint => "higher or lower";

    /// <summary>What the key to turn does. Empty if it does nothing.</summary>
    public string TurnHint => "";

    /// <summary>What the player has to do before choosing the corners. Null if they are ready.</summary>
    public string? Problem { get; }

    /// <summary>Changes to the next variant, for a plan that has a TurnHint.</summary>
    public void Turn() { }

    public BlockBox MakeBox(Vector3I first, Vector3I second, int height);

    /// <summary>Null if there is nothing to do in the box.</summary>
    public ConstructionSite? Plan(BlockBox box);

    public string Describe(BlockBox box, int height);

    /// <summary>The box between two corners, not longer than MaxLength, with the given layers.</summary>
    public static BlockBox MakeBox(Vector3I first, Vector3I second, int bottom, int top)
    {
        Vector3I farthest = (second - first).Clamp((1 - MaxLength) * Vector3I.One, (MaxLength - 1) * Vector3I.One) + first;
        return new BlockBox(first.Min(farthest) with { Y = bottom }, first.Max(farthest) with { Y = top });
    }
}
