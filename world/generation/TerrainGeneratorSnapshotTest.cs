using System.Collections.Generic;
using System.Linq;
using GdUnit4;
using Godot;
using static GdUnit4.Assertions;

namespace VoxelTown;

/// <summary>
/// Generates a fixed set of chunks and compares a hash of each with the committed baseline.
/// After an intended change to the terrain: make snapshots.
/// </summary>
[TestSuite]
[RequireGodotRuntime]
public partial class TerrainGeneratorSnapshotTest
{
    public const string BaselinePath = "res://world/generation/terrain_generator_snapshot.json";
    public const int Seed = 3293283;

    [TestCase]
    public void ChunksMatchTheBaseline()
    {
        TerrainGenerator generator = new(Seed, TestContent.World);
        Godot.Collections.Dictionary hashes = new();
        foreach (Vector3I chunkPosition in BuildPositions())
        {
            hashes[GD.VarToStr(chunkPosition)] = HashChunk(generator.Generate(chunkPosition));
        }
        AssertThat(SnapshotBaseline.Mismatches(BaselinePath, hashes))
            .AppendFailureMessage("terrain changed; if that's intended, run: make snapshots")
            .IsEmpty();
    }

    /// <summary>The chunks at the world center, then single columns far apart, to include most biomes.</summary>
    public static List<Vector3I> BuildPositions()
    {
        List<Vector3I> positions = [];
        for (int z = -2; z < 2; z++)
        {
            for (int x = -2; x < 2; x++)
            {
                for (int y = 2; y < 8; y++)
                {
                    positions.Add(new Vector3I(x, y, z));
                }
            }
        }
        for (int z = -60; z < 61; z += 30)
        {
            for (int x = -60; x < 61; x += 30)
            {
                for (int y = 1; y < 9; y++)
                {
                    positions.Add(new Vector3I(x, y, z));
                }
            }
        }
        return positions;
    }

    private static string HashChunk(ChunkData data)
    {
        // Hash the names instead of the ids, because a new block type changes the ids of the others.
        List<byte> bytes = [.. string.Join(' ', data.Blocks.Select(block => BlockRegistry.GetType(block).Key)).ToUtf8Buffer()];
        bytes.AddRange(GD.VarToBytes(new Godot.Collections.Array { data.AirCount, data.IsEnclosed, new Godot.Collections.Array<Vector3I>(data.NodeAnchors) }));
        HashingContext context = new();
        context.Start(HashingContext.HashType.Sha256);
        context.Update(bytes.ToArray());
        return context.Finish().HexEncode();
    }
}
