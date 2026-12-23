using GdUnit4;
using System.Linq;
using Godot;
using static GdUnit4.Assertions;

namespace VoxelTown;

[TestSuite]
[RequireGodotRuntime]
public partial class StrataBiomeTest
{
    public const int ChunkStartY = 80;

    [TestCase]
    public void LayersRunLevelUnderGroundOfDifferentHeights()
    {
        StrataBiome biome = new();
        biome.SurfaceBlock = BlockRegistry.GetByKey("red_sand");
        biome.BelowBlock = BlockRegistry.GetByKey("red_sand");
        biome.BuildColumnTemplates();
        byte[] low = biome.GetColumn(ChunkStartY + 10, ChunkStartY, 0, 0);
        byte[] high = biome.GetColumn(ChunkStartY + 15, ChunkStartY, 0, 0);
        byte[] rock = low[..(9 + ChunkData.PadSize)];
        AssertThat(rock).IsEqual(high[..(9 + ChunkData.PadSize)]);
        AssertThat(rock.Contains((byte)BlockRegistry.GetByKey("red_rock").Id)).IsTrue();
        AssertThat(rock.Contains((byte)BlockRegistry.GetByKey("terracotta").Id)).IsTrue();
    }

    [TestCase]
    public void MostOfTheRiseBetweenTwoTerracesIsOneCliff()
    {
        StrataBiome biome = new();
        biome.HeightCurve = new Curve();
        biome.HeightCurve.MinValue = 60.0f;
        biome.HeightCurve.MaxValue = 120.0f;
        biome.HeightCurve.AddPoint(new Vector2(0, 60), 0, 60, Curve.TangentMode.Linear, Curve.TangentMode.Linear);
        biome.HeightCurve.AddPoint(new Vector2(1, 120), 60, 0, Curve.TangentMode.Linear, Curve.TangentMode.Linear);
        // A tenth of the curve is one terrace of 6 blocks, and its cliff is in the middle.
        double belowCliff = biome.GetHeight(0.149, 0.0);
        double aboveCliff = biome.GetHeight(0.151, 0.0);
        AssertThat(aboveCliff - belowCliff).IsEqualApprox(biome.StepHeight * biome.CliffRatio, 0.1);
        AssertThat(belowCliff - biome.GetHeight(0.101, 0.0)).IsLess(biome.StepHeight * (1.0 - biome.CliffRatio));
    }
}
