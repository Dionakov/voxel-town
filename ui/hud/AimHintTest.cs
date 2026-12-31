using GdUnit4;
using Godot;
using static GdUnit4.Assertions;

namespace VoxelTown;

[TestSuite]
[RequireGodotRuntime]
public class AimHintTest
{
    private static readonly ToolStats Pickaxe = GD.Load<ItemDefinition>("res://items/data/stone_pickaxe.tres").Tool!;

    [BeforeTest]
    public void BeforeTest() => BlockRegistry.EnsureLoaded();

    [TestCase]
    public void SaysWhatTheUseButtonDoes()
    {
        AssertThat(Describe("chest", Pickaxe)!.UseText).IsEqual("Open");
        AssertThat(Describe("town_bell", Pickaxe)!.UseText).IsEqual("Ring");
        AssertThat(Describe("ripe_wheat", Pickaxe)!.UseText).IsEqual("Pick");
        AssertThat(Describe("scaffolding", Pickaxe)!.UseText).IsEqual("Hold to take the column down");
        AssertThat(Describe("apple_leaves", Pickaxe)!.UseText).IsEqual("Hold to shake the tree");
    }

    [TestCase]
    public void SaysWhichToolIsMissing()
    {
        AssertThat(Describe("node_iron_pure", BlockInteractor.ToolHand)!.Problem).IsEqual("Needs a pickaxe");
        AssertThat(Describe("node_iron_pure", Pickaxe)!.Problem).IsEqual("");
        AssertThat(Describe("node_iron_pure", Pickaxe)!.BreakText).IsEqual("Hold to mine");
    }

    [TestCase]
    public void OnlyATreeCanBeFelled()
    {
        BlockType log = BlockRegistry.GetByKey("log");
        AssertThat(AimHint.Describe(log, BlockInteractor.ToolHand, isInTree: true)!.BreakText).IsEqual("Hold to fell the tree");
        AssertThat(AimHint.Describe(log, BlockInteractor.ToolHand)).IsNull();
    }

    [TestCase]
    public void IsSilentAboutOrdinaryBlocks() => AssertThat(Describe("grass", BlockInteractor.ToolHand)).IsNull();

    [TestCase]
    public void EveryUsableBlockSaysWhatItDoes()
    {
        foreach (BlockType block in BlockRegistry.BlockTypes)
        {
            AssertThat(block.IsUsable).OverrideFailureMessage($"{block.Key}: IsUsable and UseText go together").IsEqual(block.UseText != "");
        }
    }

    private static AimHint? Describe(string blockKey, ToolStats tool) => AimHint.Describe(BlockRegistry.GetByKey(blockKey), tool);
}
