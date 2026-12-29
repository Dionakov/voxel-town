using System.Collections.Generic;
using System.Linq;
using GdUnit4;
using static GdUnit4.Assertions;

namespace VoxelTown;

[TestSuite]
[RequireGodotRuntime]
public class BlockRegistryTest
{
    [TestCase]
    public void OnlyTheFlagsOfABlockAreAddedToItsLayers()
    {
        foreach (BlockType type in BlockRegistry.BlockTypes)
        {
            int layer = BlockRegistry.GetFaceLayer(type.Id, (int)BlockFace.Top);
            AssertThat((layer & BlockRegistry.GlowFlag) != 0).AppendFailureMessage(type.Name).IsEqual(type.Glows);
            AssertThat((layer & BlockRegistry.TreeFlag) != 0).AppendFailureMessage(type.Name).IsEqual(type.IsTreePart);
        }
        AssertThat(BlockRegistry.GetByKey("magma").Glows).IsTrue();
        AssertThat(BlockRegistry.GetByKey("log").IsTreePart).IsTrue();
    }

    /// <summary>Two blocks with the same name would load as the same block, because saves identify blocks by name.</summary>
    [TestCase]
    public void NamesAreUnique()
    {
        string[] names = BlockRegistry.BlockTypes.Select(type => type.Name + type.TurnSuffix).ToArray();
        AssertThat(names).ContainsExactly(names.Distinct().ToArray());
    }

    [TestCase]
    public void ABlockThatTurnsHasATypeForEachDirection()
    {
        BlockType chest = BlockRegistry.GetByKey("chest");
        BlockType turned = BlockRegistry.GetTurned(chest, 3);
        AssertThat(turned.Id).IsNotEqual(chest.Id);
        AssertThat(turned.Key).IsEqual(chest.Key);
        AssertThat(turned.Turns).IsEqual(3);
        AssertThat(turned.IsUsable).IsTrue();
        AssertThat(BlockRegistry.GetTurned(turned, 0)).IsSame(chest);
        AssertThat(TestContent.Items.FindFor(turned)).IsSame(TestContent.Items.FindFor(chest));
        BlockType planks = BlockRegistry.GetByKey("planks");
        AssertThat(BlockRegistry.GetTurned(planks, 3)).IsSame(planks);
    }

    [TestCase]
    public void BlocksThatChangeNameExistingBlocks()
    {
        HashSet<string> keys = BlockRegistry.BlockTypes.Select(type => type.Key.ToString()).ToHashSet();
        foreach (BlockType type in BlockRegistry.BlockTypes)
        {
            AssertThat(type.PickDrops.Length == 0 || keys.Contains(type.PickedBlock)).AppendFailureMessage($"{type.Key} picked").IsTrue();
            bool growsIntoBlock = type.GrowSeconds > 0.0 && type.GrowsIntoTree == null;
            AssertThat(!growsIntoBlock || keys.Contains(type.GrowsInto)).AppendFailureMessage($"{type.Key} grown").IsTrue();
        }
    }
}
