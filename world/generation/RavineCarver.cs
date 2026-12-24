using Godot;

namespace VoxelTown;

/// <summary>
/// Dry cracks with steep walls through high ground: walk around, or build a bridge.
/// Like rivers, they follow the lines where a noise crosses 0.
/// </summary>
public class RavineCarver
{
    private readonly FastNoiseLite _pathNoise = new();
    private readonly FastNoiseLite _openingNoise = new();

    public RavineCarver(int noiseSeed)
    {
        _pathNoise.Seed = noiseSeed - 5;
        _pathNoise.Frequency = 0.006f;
        _pathNoise.FractalOctaves = 2;
        _openingNoise.Seed = noiseSeed - 6;
        _openingNoise.Frequency = 0.008f;
        _openingNoise.FractalType = FastNoiseLite.FractalTypeEnum.None;
    }

    public void MoveNoise(Vector3 shift)
    {
        _pathNoise.Offset = shift;
        _openingNoise.Offset = shift;
    }

    /// <summary>Whether a ravine cuts through this column down to its floor, provided that the ground is high enough.</summary>
    public bool IsOpenAt(int blockX, int blockZ) =>
        Mathf.Abs((double)_pathNoise.GetNoise2D(blockX, blockZ)) < Terrain.RavineFloorHalfWidth && _openingNoise.GetNoise2D(blockX, blockZ) > Terrain.RavineOpeningEnd;

    /// <summary>
    /// height: the surface height of a column, in blocks, before the ravine. Returns it once carved: the
    /// floor or a wall in a ravine, height itself elsewhere and on low ground.
    /// </summary>
    public double Carve(double height, int blockX, int blockZ)
    {
        if (height <= Terrain.RavineLowestGround)
            return height;
        double fromMiddle = Mathf.Abs((double)_pathNoise.GetNoise2D(blockX, blockZ));
        if (fromMiddle >= Terrain.RavineTopHalfWidth)
            return height;
        double fullDepth = Mathf.Min(height - Terrain.RavineFloorHeight, Terrain.RavineMaxDepth);
        double opening = Mathf.SmoothStep(Terrain.RavineOpeningStart, Terrain.RavineOpeningEnd, (double)_openingNoise.GetNoise2D(blockX, blockZ));
        double groundFactor = Mathf.SmoothStep(Terrain.RavineLowestGround, Terrain.RavineFullDepthGround, height);
        double topToFloor = 1.0 - Mathf.SmoothStep(Terrain.RavineFloorHalfWidth, Terrain.RavineTopHalfWidth, fromMiddle);
        return height - fullDepth * opening * groundFactor * topToFloor;
    }
}
