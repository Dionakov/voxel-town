using System.Collections.Generic;
using System.Linq;
using GdUnit4;
using Godot;
using static GdUnit4.Assertions;

namespace VoxelTown;

[TestSuite]
[RequireGodotRuntime]
public class BlockDiggerTest
{
    private const double LongEnough = 1000.0;
    private static readonly Vector3I Dirt = new(5, 0, 5);
    private static readonly Vector3I NodeAnchor = new(0, 0, 0);

    private readonly Dictionary<Vector3I, BlockId> _blocks = [];
    private BlockDigger _digger = null!;
    private BlockType _node = null!;

    [BeforeTest]
    public void BeforeTest()
    {
        _node = BlockRegistry.BlockTypes.First(type => type.ResourceNode != null && type.Id != BlockId.NodeFiller);
        _blocks.Clear();
        _blocks[Dirt] = BlockId.Dirt;
        foreach (Vector3I cell in NodeFootprint.GetCells(NodeAnchor))
        {
            _blocks[cell] = BlockId.NodeFiller;
        }
        _blocks[NodeAnchor] = _node.Id;
        _digger = new BlockDigger(new BlockBreaker(), TestContent.Items, new SeededRandom(1),
            position => _blocks.GetValueOrDefault(position, BlockId.Air));
    }

    [TestCase]
    public void ABlockTakesTimeThenGivesItsDrops()
    {
        double seconds = BreakRules.BreakSeconds(BlockRegistry.GetType(BlockId.Dirt), BlockInteractor.ToolHand);
        BlockDigger.Progress halfway = _digger.Dig(seconds * 0.5, Dirt, BlockInteractor.ToolHand);
        AssertThat(halfway.Finished).IsNull();
        AssertThat(halfway.Ratio).IsEqualApprox(0.5, 0.001);

        BlockDigger.DugBlock dug = _digger.Dig(seconds * 0.6, Dirt, BlockInteractor.ToolHand).Finished!;
        AssertThat(dug.Position).IsEqual(Dirt);
        AssertThat(dug.Drops.Single().Item.Id.ToString()).IsEqual("dirt");
    }

    [TestCase]
    public void AnyBlockOfANodeCountsAsItsAnchor()
    {
        double seconds = BreakRules.BreakSeconds(_node, Pickaxe);
        _digger.Dig(seconds * 0.5, NodeAnchor, Pickaxe);
        BlockDigger.Progress progress = _digger.Dig(seconds * 0.6, NodeAnchor + Vector3I.One, Pickaxe);
        AssertThat(progress.NodeAnchor).IsEqual(NodeAnchor);
        AssertThat(progress.Finished!.Position).IsEqual(NodeAnchor);
    }

    [TestCase]
    public void ANodeKeepsTheTimeLeftForTheNextRound()
    {
        double seconds = BreakRules.BreakSeconds(_node, Pickaxe);
        AssertThat(_digger.Dig(seconds * 1.5, NodeAnchor, Pickaxe).Finished).IsNotNull();
        AssertThat(_digger.Dig(seconds * 0.4, NodeAnchor, Pickaxe).Finished).IsNull();
        AssertThat(_digger.Dig(seconds * 0.2, NodeAnchor, Pickaxe).Finished).IsNotNull();
    }

    [TestCase]
    public void ANodeGivesNothingToTheWrongTool()
    {
        AssertThat(_digger.Dig(LongEnough, NodeAnchor, BlockInteractor.ToolHand).Finished!.Drops.Count).IsZero();
    }

    [TestCase]
    public void StoppingLosesTheProgress()
    {
        double seconds = BreakRules.BreakSeconds(BlockRegistry.GetType(BlockId.Dirt), BlockInteractor.ToolHand);
        _digger.Dig(seconds * 0.9, Dirt, BlockInteractor.ToolHand);
        _digger.Stop();
        AssertThat(_digger.Dig(seconds * 0.9, Dirt, BlockInteractor.ToolHand).Finished).IsNull();
    }

    private static ToolStats Pickaxe => TestContent.Items.Get("stone_pickaxe").Tool!;
}
