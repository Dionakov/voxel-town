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
        AssertThat(dug.ToRemove).ContainsExactly(Dirt);
    }

    [TestCase]
    public void ATreeTakesAsLongAsAllItsLogsThenFallsWhole()
    {
        Vector3I[] logs = [new(5, 1, 5), new(5, 2, 5), new(5, 3, 5)];
        Vector3I[] leaves = Enumerable.Range(4, Tree.MinLeaves).Select(y => new Vector3I(5, y, 5)).ToArray();
        SetAll(logs, BlockId.Log);
        SetAll(leaves, BlockId.Leaves);
        double secondsPerLog = BreakRules.BreakSeconds(BlockRegistry.GetType(BlockId.Log), BlockInteractor.ToolHand);

        BlockDigger.Progress almostDone = _digger.Dig(secondsPerLog * 2.9, logs[0], BlockInteractor.ToolHand);
        AssertThat(almostDone.Finished).IsNull();
        AssertThat(almostDone.Tree!.Logs).ContainsExactlyInAnyOrder(logs);
        BlockDigger.DugBlock dug = _digger.Dig(secondsPerLog * 0.2, logs[0], BlockInteractor.ToolHand).Finished!;
        AssertThat(dug.ToRemove.ToHashSet().SetEquals(logs.Concat(leaves))).IsTrue();
        AssertThat(dug.Drops.Single(stack => stack.Item.Id == "log").Count).IsEqual(logs.Length);
    }

    [TestCase]
    public void BothHalvesOfADoorGoForOneDoor()
    {
        Vector3I lower = new(5, 1, 5);
        _blocks[lower] = BlockRegistry.GetByKey("door").Id;
        _blocks[lower + Vector3I.Up] = BlockRegistry.GetByKey("door_top").Id;
        foreach (Vector3I aimed in new[] { lower, lower + Vector3I.Up })
        {
            BlockDigger.DugBlock dug = _digger.Dig(LongEnough, aimed, BlockInteractor.ToolHand).Finished!;
            AssertThat(dug.ToRemove).ContainsExactlyInAnyOrder(lower, lower + Vector3I.Up);
            AssertThat(dug.Drops.Single()).IsEqual(new ItemStack(TestContent.Items.Get("door"), 1));
        }
    }

    private void SetAll(IEnumerable<Vector3I> cells, BlockId block)
    {
        foreach (Vector3I cell in cells)
        {
            _blocks[cell] = block;
        }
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
