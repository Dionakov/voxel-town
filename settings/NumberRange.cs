using System;

namespace VoxelTown;

/// <summary>The range of values of a slider.</summary>
public readonly record struct NumberRange(double Min, double Max, double Step)
{
    public double Clamp(double value) => Math.Clamp(value, Min, Max);
}
