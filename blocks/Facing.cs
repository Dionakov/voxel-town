using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>Which direction a block has when the player places it.</summary>
public enum Facing
{
    // Never turned, for a block that looks the same from all sides.
    Always,
    // The front is towards the player, for example a cupboard or a window.
    ToPlayer,
    // The front is away from the player, for example a chair or the pillow of a bed.
    // ReSharper disable once UnusedMember.Global : some .tres files of blocks/data have it.
    AwayFromPlayer,
    // The high side is away from the player, for steps and roof tiles. SlopeRules can change it.
    Uphill,
}

public static class FacingRules
{
    /// <summary>The direction of a model's front after 0, 1, 2 and 3 quarter turns.</summary>
    public static readonly Vector3I[] Fronts = [Vector3I.Forward, Vector3I.Right, Vector3I.Back, Vector3I.Left];

    /// <summary>Turns a block as if it was placed by a player who looks in that direction.</summary>
    public static BlockType Face(BlockType type, Vector3 look)
    {
        int ahead = Enumerable.Range(0, Fronts.Length).MaxBy(turns => look.Dot(Fronts[turns]));
        return BlockRegistry.GetTurned(type, type.Facing == Facing.ToPlayer ? TurnAround(ahead) : ahead);
    }

    public static int TurnRight(int turns) => (turns + 1) % Fronts.Length;

    public static int TurnAround(int turns) => (turns + Fronts.Length / 2) % Fronts.Length;
}
