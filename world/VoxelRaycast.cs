using System;
using Godot;

namespace VoxelTown;

/// <summary>Voxel raycast using the Digital Differential Analyzer (DDA) algorithm.</summary>
public static class VoxelRaycast
{
    // Ends the loop even if the ray never reaches maxDistance.
    private const int MaxIterations = 300;

    /// <param name="Position">The block that was hit.</param>
    /// <param name="Normal">The direction that the hit face points to, back towards the start of the ray.</param>
    public readonly record struct Hit(Vector3I Position, Vector3I Normal, double Distance)
    {
        public Vector3I GetNeighborPosition() => Position + Normal;
    }

    /// <summary>The first block on the ray that meets the condition. Null if there is none.</summary>
    public static Hit? Raycast(Vector3 start, Vector3 direction, double maxDistance, Func<Vector3I, bool> hitCondition)
    {
        direction = direction.Normalized();
        Vector3I step = (Vector3I)direction.Sign();
        Vector3I newPosition = (Vector3I)start.Floor();
        Vector3 distancePerBlock = Vector3.Zero;
        Vector3 distanceToNext = Vector3.Zero;

        for (int axis = 0; axis < 3; axis++)
        {
            if (direction[axis] == 0.0f)
            {
                // The ray never crosses a wall on this axis
                distancePerBlock[axis] = (float)double.PositiveInfinity;
                distanceToNext[axis] = (float)double.PositiveInfinity;
                continue;
            }
            distancePerBlock[axis] = (float)Mathf.Abs(1.0 / direction[axis]);
            // Next wall: the far side of the current cell when moving +, its near side when moving -
            int nextWall = step[axis] > 0 ? newPosition[axis] + 1 : newPosition[axis];
            distanceToNext[axis] = (float)(Mathf.Abs(nextWall - (double)start[axis]) * distancePerBlock[axis]);
        }

        for (int i = 0; i < MaxIterations; i++)
        {
            int closestDirection = (int)distanceToNext.MinAxisIndex();
            if (distanceToNext[closestDirection] > maxDistance)
                return null;

            Vector3I hitNormal;
            switch (closestDirection)
            {
                case (int)Vector3.Axis.X:
                    hitNormal = Vector3I.Left * step.X;
                    break;
                case (int)Vector3.Axis.Y:
                    hitNormal = Vector3I.Down * step.Y;
                    break;
                case (int)Vector3.Axis.Z:
                    hitNormal = Vector3I.Forward * step.Z;
                    break;
                default:
                    GD.PrintErr("Unknown axis ", closestDirection);
                    return null;
            }

            newPosition -= hitNormal;

            if (hitCondition(newPosition))
                return new Hit(newPosition, hitNormal, distanceToNext[closestDirection]);

            distanceToNext[closestDirection] += distancePerBlock[closestDirection];
        }

        return null;
    }
}
