using Godot;

namespace VoxelTown;

/// <summary>Large lakes at the water level of the rivers, some with an island in the middle.</summary>
public class LakeCarver
{
    private readonly FastNoiseLite _noise;

    public LakeCarver(int noiseSeed)
    {
        _noise = (FastNoiseLite)(GD.Load<Resource>("res://world/generation/lake_noise.tres") as FastNoiseLite).Duplicate();
        _noise.Seed = noiseSeed - 4;
    }

    public void MoveNoise(Vector3 shift)
    {
        _noise.Offset = shift;
    }

    /// <summary>
    /// height: the surface height of a column, in blocks, before the lake. Returns it once carved: the
    /// shore, the bed or the island in a lake, height itself elsewhere.
    /// </summary>
    public double Carve(double height, int blockX, int blockZ)
    {
        double noise = _noise.GetNoise2D(blockX, blockZ);
        if (noise <= Terrain.LakeShoreStart)
            return height;
        double flooded = Mathf.Lerp(height, Mathf.Min(height, Terrain.LakeBedHeight), Mathf.SmoothStep(Terrain.LakeShoreStart, Terrain.LakeShoreEnd, noise));
        return Mathf.Lerp(flooded, Terrain.LakeIslandHeight, Mathf.SmoothStep(Terrain.LakeIslandStart, Terrain.LakeIslandEnd, noise));
    }
}
