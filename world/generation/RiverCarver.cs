using System;
using Godot;

namespace VoxelTown;

/// <summary>
/// Rivers follow the lines where a noise crosses 0, so they wind, join and never end. All of them
/// are at WaterLevel: through hills and mountains they cut a valley, a natural way across.
/// </summary>
public class RiverCarver
{
    private readonly FastNoiseLite _noise;

    public RiverCarver(int noiseSeed)
    {
        _noise = (FastNoiseLite)(GD.Load<Resource>("res://world/generation/river_noise.tres") as FastNoiseLite).Duplicate();
        _noise.Seed = noiseSeed - 2;
    }

    public void MoveNoise(Vector3 shift)
    {
        _noise.Offset = shift;
    }

    /// <summary>
    /// height: the surface height of a column, in blocks, before the river. Returns it once carved: the
    /// bed in the river, the side of the valley next to it, height itself farther away.
    /// </summary>
    public double Carve(double height, int blockX, int blockZ)
    {
        // The noise is negative on one bank and positive on the other: without its sign, it grows with
        // the distance to the middle.
        double fromMiddle = Mathf.Abs((double)_noise.GetNoise2D(blockX, blockZ));
        if (fromMiddle < Terrain.RiverHalfWidth)
        {
            double middleToBank = fromMiddle / Terrain.RiverHalfWidth;
            // Squared for a rounded bed, a parabola from bank to bank, instead of a V.
            return Mathf.Lerp(Terrain.RiverBedHeight, Terrain.RiverBankHeight, Math.Pow(middleToBank, 2));
        }
        double valleyHalfWidth = Terrain.RiverValleyHalfWidth + (height - Terrain.WaterLevel) * Terrain.RiverValleyWideningPerBlock;
        if (fromMiddle >= valleyHalfWidth)
            return height;
        return Mathf.Lerp(Terrain.RiverBankHeight, height, Mathf.SmoothStep(Terrain.RiverHalfWidth, valleyHalfWidth, fromMiddle));
    }
}
