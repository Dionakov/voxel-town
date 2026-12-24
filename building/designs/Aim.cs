using System;
using Godot;

namespace VoxelTown;

/// <summary>How the player points at a block: by looking at it, or with the mouse on the map.</summary>
/// <param name="CanAct">Returns false while a menu uses the mouse.</param>
/// <param name="Distance">How far to look for a block, in blocks.</param>
public sealed record Aim(Func<bool> CanAct, Func<(Vector3 From, Vector3 Direction)> GetRay, double Distance)
{
    /// <summary>
    /// How far the player can point by looking, in blocks. It is farther than they can reach, so that they
    /// can point at a whole building.
    /// </summary>
    private const double LookingDistance = 40.0;

    public static Aim Of(Player player) =>
        new(player.CanAct, () => (player.Camera.GlobalPosition, -player.Camera.GlobalBasis.Z), LookingDistance);

    /// <summary>The block that the player points at, including furniture and plants. Null if there is none.</summary>
    public Vector3I? FindBlock(World world)
    {
        (Vector3 from, Vector3 direction) = GetRay();
        return VoxelRaycast.Raycast(from, direction, Distance, world.IsTargetable)?.Position;
    }

    /// <summary>
    /// The ground that the player points at. If they point at a tree, it is the ground below. Null if there is none.
    /// </summary>
    public Vector3I? FindGround(World world)
    {
        (Vector3 from, Vector3 direction) = GetRay();
        return VoxelRaycast.Raycast(from, direction, Distance, world.IsSolid) is VoxelRaycast.Hit hit
            ? GroundSearch.FindBelow(world, hit.Position)
            : null;
    }
}
