using System.Collections.Generic;
using System.Linq;
using System;
using GdUnit4;
using System.Runtime.InteropServices;
using Godot;
using static GdUnit4.Assertions;

namespace VoxelTown;

/// <summary>
/// Meshes a fixed set of chunks and compares a hash of every surface with the committed
/// baseline. After an intended change to the meshes: make snapshots.
/// </summary>
[TestSuite]
[RequireGodotRuntime]
public partial class ChunkMesherSnapshotTest
{
    public const string BaselinePath = "res://world/chunks/meshing/chunk_mesher_snapshot.json";
    public const int Seed = 3293283;

    [TestCase]
    public void MeshesMatchTheBaseline()
    {
        Dictionary<string, ChunkData> cases = BuildCases();
        Godot.Collections.Dictionary hashes = new();
        foreach (string caseName in cases.Keys)
        {
            hashes[caseName] = HashSurfaces(Mesh(cases[caseName], CasePosition(caseName)));
        }
        AssertThat(SnapshotBaseline.Mismatches(BaselinePath, hashes))
            .AppendFailureMessage("meshes changed; if that's intended, run: make snapshots")
            .IsEmpty();
    }

    public static Godot.Collections.Array Mesh(ChunkData data, Vector3I chunkPosition)
    {
        ChunkSurfaces surfaces = ChunkMesher.Build(data, chunkPosition);
        return surfaces.IsEmpty() ? [] : [surfaces.Blocks, surfaces.Plants, surfaces.Water];
    }

    public static Dictionary<string, ChunkData> BuildCases()
    {
        Dictionary<string, ChunkData> cases = new()
        {
            ["one_cube"] = ChunkHelper.FillOneCube(),
            ["checkerboard"] = ChunkHelper.FillCheckerboard(),
            ["full"] = ChunkHelper.FillFull(),
            ["one_block_on_floor"] = ChunkHelper.FillOneBlockOnFloor(),
            ["one_block_step"] = ChunkHelper.FillOneBlockStep(),
            ["one_block_pit"] = ChunkHelper.FillOneBlockPit(),
            ["inside_corner"] = ChunkHelper.FillInsideCorner(),
            ["two_block_wide_tunnel"] = ChunkHelper.FillTwoBlockWideTunnel(),
            ["border_crossing"] = ChunkHelper.FillBorderCrossing(),
        };
        TerrainGenerator generator = new(Seed, TestContent.World);
        for (int z = -3; z < 3; z++)
        {
            for (int x = -3; x < 3; x++)
            {
                for (int y = -1; y < 5; y++)
                {
                    ChunkData data = generator.Generate(new Vector3I(x, y, z));
                    if (data.NeedsMesh())
                    {
                        cases[$"gen_{x}_{y}_{z}"] = data;
                    }
                }
            }
        }
        return cases;
    }

    public static Vector3I CasePosition(string caseName)
    {
        if (!caseName.StartsWith("gen_"))
            return Vector3I.Zero;
        string[] parts = caseName.Split("_");
        return new Vector3I(parts[1].ToInt(), parts[2].ToInt(), parts[3].ToInt());
    }

    private static string HashSurfaces(Godot.Collections.Array surfaces)
    {
        if (surfaces.Count == 0)
            return "empty";
        List<byte> bytes = [];
        foreach (Godot.Collections.Array arrays in surfaces)
        {
            bytes.AddRange(GD.VarToBytes(arrays.Count));
            if (arrays.Count == 0)
                continue;
            bytes.AddRange(MemoryMarshal.AsBytes<Vector3>((Vector3[])arrays[(int)Godot.Mesh.ArrayType.Vertex]));
            bytes.AddRange(MemoryMarshal.AsBytes<Vector3>((Vector3[])arrays[(int)Godot.Mesh.ArrayType.Normal]));
            bytes.AddRange(MemoryMarshal.AsBytes<Vector2>((Vector2[])arrays[(int)Godot.Mesh.ArrayType.TexUV]));
            bytes.AddRange(MemoryMarshal.AsBytes<Vector2>((Vector2[])arrays[(int)Godot.Mesh.ArrayType.TexUV2]));
        }
        HashingContext context = new();
        context.Start(HashingContext.HashType.Sha256);
        context.Update(bytes.ToArray());
        return context.Finish().HexEncode();
    }
}
