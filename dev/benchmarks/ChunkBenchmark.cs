#if TOOLS
using System.Collections.Generic;
using Godot;

namespace VoxelTown;

[Tool]
public partial class ChunkBenchmark : EditorScript
{
    private const int Iterations = 20;

    private static readonly PackedScene ChunkScene = GD.Load<PackedScene>("res://world/chunks/chunk.scn");

    public override void _Run()
    {
        List<long> fillDurations = [];
        List<long> buildDurations = [];
        List<long> totalDurations = [];
        for (int i = 0; i < Iterations; i++)
        {
            Utils.CallDuration<ChunkData> fill = Utils.Duration(() => ChunkHelper.FillNormal(new Vector3I(0, 3, 0)));
            fillDurations.Add(fill.Us);

            Chunk chunk = ChunkScene.Instantiate<Chunk>();
            ulong buildStart = Time.GetTicksUsec();
            chunk.Rebuild(fill.Result);
            long buildDuration = (long)(Time.GetTicksUsec() - buildStart);
            buildDurations.Add(buildDuration);
            totalDurations.Add(fill.Us + buildDuration);
            chunk.Free();
        }

        GD.Print("CHUNK REBUILD BENCHMARK RESULT");
        GD.Print("Iterations: ", Iterations);
        GD.Print($"Average fill duration: {Utils.Average(fillDurations) / 1000.0:F2}ms");
        GD.Print($"Average build duration: {Utils.Average(buildDurations) / 1000.0:F2}ms");
        GD.Print($"Average total duration: {Utils.Average(totalDurations) / 1000.0:F2}ms");
    }
}
#endif
