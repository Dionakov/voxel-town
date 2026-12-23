using GdUnit4;
using Godot;
using static GdUnit4.Assertions;

namespace VoxelTown;

[TestSuite]
[RequireGodotRuntime]
public partial class BlockRegistryTest
{
    [TestCase]
    public void OnlyGlowingBlocksCarryTheGlowFlag()
    {
        int[] layers = BlockRegistry.GetFaceLayerTable();
        foreach (BlockType type in BlockRegistry.BlockTypes)
        {
            bool isFlagged = layers[type.Id * BlockRegistry.FaceCount] >= BlockRegistry.GlowFlag;
            AssertThat(isFlagged).AppendFailureMessage(type.Name).IsEqual(type.Glows);
        }
        AssertThat(BlockRegistry.GetByKey("magma").Glows).IsTrue();
    }
}
