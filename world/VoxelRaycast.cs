using System;
using Godot;

namespace VoxelTown;

/// <summary>Voxel raycast using the Digital Differential Analyzer (DDA) algorithm.</summary>
public static class VoxelRaycast
{
    // failsafe just in case
    public const int MaxIterations = 300;

    public class Hit
    {
        public bool NoHit { get; set; }
        public Vector3I Position { get; set; }
        public Vector3I Normal { get; set; }
        public double Distance { get; set; }

        public static VoxelRaycast.Hit BuildNoHit()
        {
            VoxelRaycast.Hit hit = new Hit();
            hit.NoHit = true;
            return hit;
        }

        public static VoxelRaycast.Hit BuildHit(Vector3I position, Vector3I normal, double distance)
        {
            VoxelRaycast.Hit hit = new Hit();
            hit.Position = position;
            hit.Normal = normal;
            hit.Distance = distance;
            return hit;
        }

        public Vector3I GetNeighborPosition() => Position + Normal;

        public override string ToString() =>
            $"Hit[no_hit: {NoHit}, position: {Position}, normal: {Normal}, distance: {Distance}]";

        public bool Equals(VoxelRaycast.Hit other) =>
            other.NoHit == NoHit && other.Position == Position && other.Normal == Normal && Mathf.IsEqualApprox(other.Distance, Distance);
    }

    public static VoxelRaycast.Hit Raycast(Vector3 start, Vector3 direction, double maxDistance, Func<Vector3I, bool> hitCondition)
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
                return Hit.BuildNoHit();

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
                    return Hit.BuildNoHit();
            }

            newPosition -= hitNormal;

            if (hitCondition(newPosition))
                return Hit.BuildHit(newPosition, hitNormal, distanceToNext[closestDirection]);

            distanceToNext[closestDirection] += distancePerBlock[closestDirection];
        }

        return Hit.BuildNoHit();
    }
}
