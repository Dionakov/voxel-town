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
}
