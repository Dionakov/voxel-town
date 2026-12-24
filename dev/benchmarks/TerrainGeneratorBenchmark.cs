#if TOOLS
using System.Collections.Generic;
using Godot;

namespace VoxelTown;

/// <summary>
/// Times the generator on the chunks of the snapshot test, then on one chunk repeatedly.
/// Run from the script editor (File > Run), or: load(this path).run() in execute_script.
/// </summary>
[Tool]
public partial class TerrainGeneratorBenchmark : EditorScript
{
    private const int Passes = 5;
    private const int SingleChunkRuns = 500;

    public override void _Run()
    {
        RunButton();
    }

    private static void RunButton()
    {
        TimeSnapshotChunks();
        TimeSingleChunk();
    }

    private static void TimeSnapshotChunks()
    {
        TerrainGenerator generator = new(TerrainGeneratorSnapshotTest.Seed, WorldContent.Load());
        List<Vector3I> positions = TerrainGeneratorSnapshotTest.BuildPositions();
        List<int> passDurations = [];
        for (int passIndex = 0; passIndex < Passes; passIndex++)
        {
            long start = (long)Time.GetTicksUsec();
            foreach (Vector3I chunkPosition in positions)
            {
                generator.Generate(chunkPosition);
            }
            passDurations.Add((int)((long)Time.GetTicksUsec() - start));
        }
        passDurations.Sort();
        double bestMs = passDurations[0] / 1000.0 / positions.Count;
        double medianMs = passDurations[Passes / 2] / 1000.0 / positions.Count;
        GD.Print($"Terrain: {positions.Count} chunks, per chunk best {bestMs:F3} ms, median {medianMs:F3} ms");
    }

    private static void TimeSingleChunk()
    {
        TerrainGenerator generator = new(0, WorldContent.Load());
        long[] times = new long[SingleChunkRuns];
        for (int i = 0; i < SingleChunkRuns; i++)
        {
            times[i] = Utils.Duration(() => generator.Generate(new Vector3I(0, 4, 0))).Us;
        }
        GD.Print($"Terrain: chunk (0, 4, 0) {SingleChunkRuns} times, average {Utils.Average(times) / 1000.0:F3} ms");
    }

    /// <summary>Prints the first biome's column templates (debug aid, not run by default).</summary>
    private static void PrintColumnTemplates()
    {
        WorldContent content = WorldContent.Load();
        // Creating a generator builds the column templates of the biomes.
        _ = new TerrainGenerator(0, content);
        IReadOnlyList<BlockId[]> templates = content.Biomes.All[0].ColumnTemplates;
        List<string> output = [];
        for (int h = 0; h < templates[0].Length; h++)
        {
            string line = $"[b]{(h - 1),2}[/b] ";
            for (int v = 0; v < templates.Count; v++)
            {
                string block = $"{templates[v][h]} ";
                bool isNeighbor = h == 0 || h == templates[0].Length - 1;
                line += $"[color={(isNeighbor ? "red" : "green")}]{block}[/color]";
            }
            output.Insert(0, line);
        }
        foreach (string line in output)
        {
            GD.PrintRich(line);
        }
    }
}
#endif
