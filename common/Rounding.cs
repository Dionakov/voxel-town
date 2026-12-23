using System;
using Godot;

namespace VoxelTown;

/// <summary>
/// Halves round away from zero (0.5 -> 1, 2.5 -> 3), like the engine does. Mathf rounds them to the
/// nearest even number (0.5 -> 0, 2.5 -> 2), which would generate different terrain.
/// </summary>
public static class Rounding
{
    public static double Round(double value) => Math.Round(value, MidpointRounding.AwayFromZero);

    public static int RoundToInt(double value) => (int)Round(value);

    public static Vector2 RoundHalfAwayFromZero(this Vector2 vector) =>
        new((float)Round(vector.X), (float)Round(vector.Y));

    public static Vector3 RoundHalfAwayFromZero(this Vector3 vector) =>
        new((float)Round(vector.X), (float)Round(vector.Y), (float)Round(vector.Z));
}
