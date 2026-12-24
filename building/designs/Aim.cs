using System;
using Godot;

namespace VoxelTown;

/// <summary>How the player points at a place: by looking at it, or with the mouse on the map.</summary>
/// <param name="CanAct">False while a menu has the mouse.</param>
/// <param name="Distance">In blocks.</param>
public sealed record Aim(Func<bool> CanAct, Func<(Vector3 From, Vector3 Direction)> GetRay, double Distance)
{
    /// <summary>Farther than a hand reaches, to see a whole building.</summary>
    private const double LookingDistance = 40.0;

    public static Aim Of(Player player) =>
        new(player.CanAct, () => (player.Camera.GlobalPosition, -player.Camera.GlobalBasis.Z), LookingDistance);

    /// <summary>The block there, furniture and plants included. Null if there's none.</summary>
    public Vector3I? FindBlock(World world)
    {
        (Vector3 from, Vector3 direction) = GetRay();
        return VoxelRaycast.Raycast(from, direction, Distance, world.IsTargetable)?.Position;
    }

    /// <summary>The ground there, also through a tree. Null if there's none.</summary>
    public Vector3I? FindGround(World world)
    {
        (Vector3 from, Vector3 direction) = GetRay();
        return VoxelRaycast.Raycast(from, direction, Distance, world.IsSolid) is VoxelRaycast.Hit hit
            ? GroundSearch.FindBelow(world, hit.Position)
            : null;
    }
}
