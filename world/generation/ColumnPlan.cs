using System.Collections.Generic;
using Godot;

namespace VoxelTown;

/// <summary>
/// What the 9 chunks stacked at one place share: the ground under each block column (padding
/// included) and the features standing on it. Built once, read by every layer, never changed after.
/// </summary>
public class ColumnPlan
{
    /// <summary>Lowest corner of the chunk, in blocks. The padding starts one block before it.</summary>
    public Vector2I Start { get; set; }
    /// <summary>Index: (x + PadSize) + (z + PadSize) * DataSize, with x and z local to the chunk.</summary>
    public int[] Heights { get; set; } = [];
    public byte[] BiomeIds { get; set; } = [];
    /// <summary>Every block below this y is stone, nodes aside.</summary>
    public int LowestNonStone { get; set; } = Terrain.MaxSurfaceHeight;
    public int MaxHeight { get; set; }
    public List<NodePlacer.NodePlan> Nodes { get; set; } = [];
    public List<TreePlacer.TreePlan> Trees { get; set; } = [];
    public List<LandmarkPlan> Landmarks { get; set; } = [];
    /// <summary>The blocks of those landmarks in this column, by world position.</summary>
    public Dictionary<Vector3I, int> LandmarkBlocks { get; set; } = [];
    public int HighestLandmarkBlock { get; set; }
    public List<NodePlacer.NodePlan> LandmarkNodes { get; set; } = [];
    /// <summary>Block id by column index, instead of the surface block.</summary>
    public Dictionary<int, int> GroundPatches { get; set; } = [];
    public List<OldRoadPlacer.Road> Roads { get; set; } = [];
    /// <summary>Column indices whose surface block is an old road.</summary>
    public Dictionary<int, bool> RoadColumns { get; set; } = [];
    /// <summary>Block id by column index, on top of the surface block.</summary>
    public Dictionary<int, int> GroundPlants { get; set; } = [];

    public ColumnPlan(Vector2I columnStart, TerrainShape shape)
    {
        Start = columnStart;
        Heights = new int[ChunkData.DataSize * ChunkData.DataSize];
        BiomeIds = new byte[ChunkData.DataSize * ChunkData.DataSize];
        for (int index = 0; index < Heights.Length; index++)
        {
            Vector2I block = ToBlock(index);
            Vector2I heightAndBiome = shape.Sample(block.X, block.Y);
            Heights[index] = heightAndBiome.X;
            BiomeIds[index] = (byte)heightAndBiome.Y;
            MaxHeight = Mathf.Max(MaxHeight, heightAndBiome.X);
            LowestNonStone = Mathf.Min(LowestNonStone, BiomeRegistry.GetBiome(heightAndBiome.Y).GetLowestNonStone(heightAndBiome.X));
        }
    }

    public int GetHeight(int localX, int localZ) => Heights[ToIndex(localX, localZ)];

    public static int ToIndex(int localX, int localZ) =>
        localX + ChunkData.PadSize + (localZ + ChunkData.PadSize) * ChunkData.DataSize;

    public Vector2I ToBlock(int index) => Start + ToLocal(index);

    public static Vector2I ToLocal(int index)
    {
        return new Vector2I(index % ChunkData.DataSize, index / ChunkData.DataSize) - Vector2I.One * ChunkData.PadSize;
    }

    public static bool IsPadding(int index)
    {
        Vector2I local = ToLocal(index);
        return local != local.Clamp(0, ChunkData.ChunkSize - 1);
    }
}
