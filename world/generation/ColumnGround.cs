using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>
/// The bare ground of a chunk column: its height and its biome under each block column, padding included.
/// Index: (x + PadSize) + (z + PadSize) * DataSize, with x and z local to the chunk.
/// </summary>
public class ColumnGround
{
    public const int ColumnCount = ChunkData.DataSize * ChunkData.DataSize;

    /// <summary>The lowest corner of the chunk, in blocks. The padding starts one block before it.</summary>
    public Vector2I Start { get; }
    /// <summary>The y of the first air block above each column.</summary>
    public int[] Heights { get; }
    public BiomeDefinition[] Biomes { get; }

    public ColumnGround(Vector2I start, TerrainShape shape)
    {
        Start = start;
        TerrainShape.Column[] columns = Enumerable.Range(0, ColumnCount)
            .Select(ToBlock)
            .Select(block => shape.Sample(block.X, block.Y))
            .ToArray();
        Heights = columns.Select(column => column.SurfaceHeight).ToArray();
        Biomes = columns.Select(column => column.Biome).ToArray();
    }

    /// <summary>Every block below this y is stone.</summary>
    public int GetLowestNonStone() =>
        Heights.Zip(Biomes, (height, biome) => biome.GetLowestNonStone(height)).Min();

    /// <summary>Whether the column is in the chunk, padding included, or at most this many blocks away from it.</summary>
    public bool IsWithin(int distance, Vector2I block)
    {
        Vector2I first = Start - Vector2I.One * (ChunkData.PadSize + distance);
        Vector2I last = Start + Vector2I.One * (ChunkData.ChunkSize + ChunkData.PadSize - 1 + distance);
        return block == block.Clamp(first, last);
    }

    public Vector2I ToBlock(int index) => Start + ToLocal(index);

    public static int ToIndex(int localX, int localZ) =>
        localX + ChunkData.PadSize + (localZ + ChunkData.PadSize) * ChunkData.DataSize;

    public static Vector2I ToLocal(int index) =>
        new Vector2I(index % ChunkData.DataSize, index / ChunkData.DataSize) - Vector2I.One * ChunkData.PadSize;

    public static bool IsPadding(int index)
    {
        Vector2I local = ToLocal(index);
        return local != local.Clamp(0, ChunkData.ChunkSize - 1);
    }
}
