#if TOOLS
using System.Collections.Generic;
using Godot;

namespace VoxelTown;

/// <summary>
/// Times the mesher on the generated chunks of the snapshot test.
/// Run from the script editor (File > Run), or: load(this path).run() in execute_script.
/// </summary>
[Tool]
public partial class ChunkMesherBenchmark : EditorScript
{
    private const int Passes = 5;

    public override void _Run()
    {
        RunButton();
    }

    private static void RunButton()
    {
        Dictionary<string, ChunkData> cases = ChunkMesherSnapshotTest.BuildCases();
        List<string> generated = [];
        foreach (string caseName in cases.Keys)
        {
            if (caseName.StartsWith("gen_"))
            {
                generated.Add(caseName);
            }
        }
        List<int> passDurations = [];
        for (int passIndex = 0; passIndex < Passes; passIndex++)
        {
            long start = (long)Time.GetTicksUsec();
            foreach (string caseName in generated)
            {
                ChunkMesherSnapshotTest.Mesh(cases[caseName], ChunkMesherSnapshotTest.CasePosition(caseName));
            }
            passDurations.Add((int)((long)Time.GetTicksUsec() - start));
        }
        passDurations.Sort();
        double bestMs = passDurations[0] / 1000.0 / generated.Count;
        double medianMs = passDurations[Passes / 2] / 1000.0 / generated.Count;
        GD.Print($"Mesher: {generated.Count} generated chunks, per chunk best {bestMs:F3} ms, median {medianMs:F3} ms");
    }
}
#endif
