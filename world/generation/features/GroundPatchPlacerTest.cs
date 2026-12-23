using System.Collections.Generic;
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
        ColumnGround ground = new(Vector2I.Zero, new(1, TestContent.World.Biomes));
        int index = ColumnGround.ToIndex(5, 5);
        new GroundPatchPlacer(1).Draw(canvas, ground.Heights[index] - 8, ground, new Dictionary<int, int> { [index] = BlockRegistry.StoneId });
        AssertThat(canvas.GetBlock(new Vector3I(5, 8, 5))).IsEqual(BlockRegistry.DirtId);
        AssertThat(canvas.GetBlock(new Vector3I(5, 7, 5))).IsEqual(BlockRegistry.StoneId);
        AssertThat(canvas.GetBlock(new Vector3I(5, 6, 5))).IsEqual(BlockRegistry.DirtId);
    }
}
