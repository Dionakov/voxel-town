using System.Collections.Generic;
using GdUnit4;
using Godot;
using static GdUnit4.Assertions;

namespace VoxelTown;

[TestSuite]
[RequireGodotRuntime]
public class GroundPatchPlacerTest
{
    [TestCase]
    public void APatchReplacesTheTopBlockOnly()
    {
        ChunkCanvas canvas = new([.. ChunkData.FilledWith(BlockId.Dirt).Blocks], 0);
        ColumnGround ground = new(Vector2I.Zero, new TerrainShape(1, TestContent.World.Biomes));
        int index = ColumnGround.ToIndex(5, 5);
        new GroundPatchPlacer(1).Draw(canvas, ground.Heights[index] - 8, ground, new Dictionary<int, BlockId> { [index] = BlockId.Stone });
        AssertThat(canvas.GetBlock(new Vector3I(5, 8, 5))).IsEqual(BlockId.Dirt);
        AssertThat(canvas.GetBlock(new Vector3I(5, 7, 5))).IsEqual(BlockId.Stone);
        AssertThat(canvas.GetBlock(new Vector3I(5, 6, 5))).IsEqual(BlockId.Dirt);
    }
}
