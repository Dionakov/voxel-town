using System.Collections.Generic;
using System.Linq;
using GdUnit4;
using Godot;
using static GdUnit4.Assertions;

namespace VoxelTown;

[TestSuite]
[RequireGodotRuntime]
public class TreeTest
{
    private const int TrunkHeight = 5;
    private static readonly Vector3I Base = new(8, 1, 8);

    private readonly Dictionary<Vector3I, BlockId> _blocks = [];

    [BeforeTest]
    public void BeforeTest()
    {
        _blocks.Clear();
    }

    [TestCase]
    public void AnyLogFindsTheWholeTree()
    {
        Plant("oak");
        foreach (int height in Enumerable.Range(0, TrunkHeight))
        {
            Tree tree = Find(Base + Vector3I.Up * height)!;
            AssertThat(tree.Logs).HasSize(TrunkHeight);
            AssertThat(tree.Blocks.ToHashSet().SetEquals(_blocks.Keys)).IsTrue();
            AssertThat(tree.Base).IsEqual(Base);
            AssertThat(tree.Bounds.Position.Y).IsEqual(Base.Y);
            AssertThat(_blocks.Keys.All(cell => tree.Bounds.Encloses(new Aabb(cell, Vector3.One)))).IsTrue();
        }
    }

    [TestCase]
    public void AnyLeafFindsItsTree()
    {
        Plant("oak");
        Tree expected = Find(Base)!;
        foreach (Vector3I leaf in expected.Leaves)
        {
            AssertThat(Tree.FindAround(leaf, GetBlock)!.Base).IsEqual(Base);
        }
        foreach (Vector3I log in expected.Logs)
        {
            _blocks.Remove(log);
        }
        AssertThat(Tree.FindAround(expected.Leaves[0], GetBlock)).IsNull();
    }

    [TestCase]
    public void LogsWithoutLeavesAreNotATree()
    {
        _blocks[Base] = BlockId.Log;
        _blocks[Base + Vector3I.Up] = BlockId.Log;
        AssertThat(Find(Base)).IsNull();
    }

    [TestCase]
    public void LeavesAndEmptySpaceAreNotATree()
    {
        Plant("oak");
        AssertThat(Find(Base + Vector3I.Up * TrunkHeight)).IsNull();
        AssertThat(Find(Base + Vector3I.Right * 5)).IsNull();
    }

    [TestCase]
    public void AFelledTreeGivesItsLogsFiberAndASeed()
    {
        Plant("oak");
        IReadOnlyList<ItemStack> drops = BreakRules.RollTreeDrops(
            Find(Base)!, GetBlock, BlockInteractor.ToolHand, TestContent.Items, new SeededRandom(1));
        AssertThat(CountOf(drops, "log")).IsEqual(TrunkHeight);
        AssertThat(CountOf(drops, "fiber")).IsEqual(4);
        AssertThat(CountOf(drops, "tree_seeds")).IsBetween(1, 2);
    }

    [TestCase]
    public void AnAppleTreeGivesMoreApplesAndItsOwnSeeds()
    {
        Plant("apple_tree");
        IReadOnlyList<ItemStack> drops = BreakRules.RollTreeDrops(
            Find(Base)!, GetBlock, BlockInteractor.ToolHand, TestContent.Items, new SeededRandom(1));
        AssertThat(CountOf(drops, "apple")).IsGreaterEqual(4);
        AssertThat(CountOf(drops, "apple_seeds")).IsGreaterEqual(1);
    }

    [TestCase]
    public void AShakenAppleTreeGivesTheAppleOfEachLeaf()
    {
        Plant("apple_tree");
        Tree tree = Find(Base)!;
        IReadOnlyList<ItemStack> drops = BreakRules.RollPickDrops(
            tree.Leaves.Select(leaf => BlockRegistry.GetType(GetBlock(leaf))), TestContent.Items, new SeededRandom(1));
        AssertThat(CountOf(drops, "apple")).IsEqual(tree.Leaves.Count);
    }

    private static int CountOf(IEnumerable<ItemStack> stacks, string itemId) =>
        stacks.Where(stack => stack.Item.Id == itemId).Sum(stack => stack.Count);

    private Tree? Find(Vector3I log) => Tree.Find(log, GetBlock);

    private BlockId GetBlock(Vector3I cell) => _blocks.GetValueOrDefault(cell, BlockId.Air);

    private void Plant(string speciesName)
    {
        BlockRegistry.EnsureLoaded();
        ChunkCanvas canvas = new(new BlockId[ChunkData.DataBlockCount], ChunkData.ChunkBlockCount);
        TreePlacer.DrawTree(canvas, Base, TestContent.Keep(GD.Load<TreeSpecies>($"res://world/generation/features/trees/{speciesName}.tres")), TrunkHeight);
        canvas.ToChunkData([]).Foreach((cell, block) =>
        {
            if (block != BlockId.Air)
            {
                _blocks[cell] = block;
            }
        });
    }
}
