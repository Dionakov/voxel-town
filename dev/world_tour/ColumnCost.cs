using System.Collections.Generic;
using Godot;

namespace VoxelTown;

/// <summary>Generates and meshes patches of whole chunk columns in several worlds, as streaming does.</summary>
public partial class ColumnCost : SceneTree
{
    public static readonly int[] Seeds = [1, 42, 3293283];
    public const int PatchesPerSeed = 5;
    public const int PatchSide = 4;
    public const int SpreadChunks = 150;

    public override void _Initialize()
    {
        WorldContent content = WorldContent.Load();
        int generateUsec = 0;
        int meshUsec = 0;
        int triangleCount = 0;
        int slowestUsec = 0;
        foreach (int worldSeed in Seeds)
        {
            TerrainGenerator generator = new(worldSeed, content);
            RandomNumberGenerator rng = new();
            rng.Seed = 7;
            List<Vector2I> columns = [];
            for (int patchIndex = 0; patchIndex < PatchesPerSeed; patchIndex++)
            {
                Vector2I corner = new Vector2I(rng.RandiRange(-SpreadChunks, SpreadChunks), rng.RandiRange(-SpreadChunks, SpreadChunks));
                for (int index = 0; index < PatchSide * PatchSide; index++)
                {
                    columns.Add(corner + new Vector2I(index % PatchSide, index / PatchSide));
                }
            }
            foreach (Vector2I column in columns)
            {
                for (int layer = 0; layer < World.WorldHeight; layer++)
                {
                    Vector3I chunkPosition = new Vector3I(column.X, layer, column.Y);
                    long startUsec = (long)Time.GetTicksUsec();
                    ChunkData data = generator.Generate(chunkPosition);
                    long generatedUsec = (long)Time.GetTicksUsec();
                    if (data.NeedsMesh())
                    {
                        ChunkSurfaces surfaces = ChunkMesher.Build(data, chunkPosition);
                        if (surfaces.Blocks.Count > 0)
                        {
                            triangleCount += surfaces.Blocks[(int)Mesh.ArrayType.Vertex].AsGodotArray().Count / 3;
                        }
                    }
                    long doneUsec = (long)Time.GetTicksUsec();
                    generateUsec += (int)(generatedUsec - startUsec);
                    meshUsec += (int)(doneUsec - generatedUsec);
                    slowestUsec = (int)Mathf.Max(slowestUsec, doneUsec - startUsec);
                }
            }
        }
        int columnCount = Seeds.Length * PatchesPerSeed * PatchSide * PatchSide;
        GD.Print($"COST per column of {World.WorldHeight} chunks: generate {generateUsec / 1000.0 / columnCount:F2} ms, mesh {meshUsec / 1000.0 / columnCount:F2} ms, {triangleCount / columnCount} triangles; slowest chunk {slowestUsec / 1000.0:F1} ms");
        Quit();
    }
}
