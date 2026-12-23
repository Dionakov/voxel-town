using System;

namespace VoxelTown;

/// <summary>The values that a slider can take.</summary>
public readonly record struct NumberRange(double Min, double Max, double Step)
{
    public double Clamp(double value) => Math.Clamp(value, Min, Max);
}
