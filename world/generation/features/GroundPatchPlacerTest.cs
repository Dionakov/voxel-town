using GdUnit4;
using Godot;
using static GdUnit4.Assertions;

namespace VoxelTown;

[TestSuite]
[RequireGodotRuntime]
public partial class GroundPatchPlacerTest
{
    [TestCase]
    public void APatchReplacesTheTopBlockOnly()
    {
        ChunkCanvas canvas = new([.. ChunkData.FilledWith(BlockRegistry.DirtId).Blocks], 0);
        ColumnPlan plan = new(Vector2I.Zero, new(1, TestContent.World.Biomes));
        int index = ColumnPlan.ToIndex(5, 5);
        plan.GroundPatches = new() { [index] = BlockRegistry.StoneId };
        new GroundPatchPlacer(1).Draw(canvas, plan.Heights[index] - 8, plan);
        AssertThat(canvas.GetBlock(new Vector3I(5, 8, 5))).IsEqual(BlockRegistry.DirtId);
        AssertThat(canvas.GetBlock(new Vector3I(5, 7, 5))).IsEqual(BlockRegistry.StoneId);
        AssertThat(canvas.GetBlock(new Vector3I(5, 6, 5))).IsEqual(BlockRegistry.DirtId);
    }
}
