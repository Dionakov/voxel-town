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
        foreach (BlockType type in BlockRegistry.BlockTypes)
        {
            bool isFlagged = BlockRegistry.GetFaceLayer(type.Id, (int)BlockFace.Top) >= BlockRegistry.GlowFlag;
            AssertThat(isFlagged).AppendFailureMessage(type.Name).IsEqual(type.Glows);
        }
        AssertThat(BlockRegistry.GetByKey("magma").Glows).IsTrue();
    }
}
