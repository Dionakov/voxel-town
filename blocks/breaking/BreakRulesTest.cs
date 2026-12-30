using System.Collections.Generic;
using System.Linq;
using GdUnit4;
using Godot;
using static GdUnit4.Assertions;

namespace VoxelTown;

[TestSuite]
[RequireGodotRuntime]
public class BreakRulesTest
{
    private const ToolKind None = ToolKind.None;
    private const ToolKind Pickaxe = ToolKind.Pickaxe;
    private const ToolKind Axe = ToolKind.Axe;
    private const double Slow = BreakRules.CannotHarvestTimeRatio;
    private const double Epsilon = 0.0001;

    // Blocks that need no tool: always harvestable, the right tool only speeds things up.
    [TestCase(0.6, None, false, None, 1.0, 0.6, true)] // hand on soft block
    [TestCase(0.6, None, false, Pickaxe, 4.0, 0.6, true)] // pickaxe on soft block is not faster
    [TestCase(2.0, Axe, false, None, 1.0, 2.0, true)] // hand on axe block
    [TestCase(2.0, Axe, false, Axe, 2.0, 1.0, true)] // axe on axe block is faster
    [TestCase(2.0, Axe, false, Pickaxe, 4.0, 2.0, true)] // pickaxe on axe block is not faster
    // Blocks that need a tool: the wrong tool is slowed down and drops nothing.
    [TestCase(4.0, Pickaxe, true, None, 1.0, 4.0 * Slow, false)] // hand on tool-only block
    [TestCase(4.0, Pickaxe, true, Axe, 2.0, 4.0 * Slow, false)] // wrong tool on tool-only block
    [TestCase(4.0, Pickaxe, true, Pickaxe, 2.0, 2.0, true)] // right tool on tool-only block
    [TestCase(4.0, Pickaxe, true, Pickaxe, 4.0, 1.0, true)] // faster right tool on tool-only block
    public void BreakSecondsAndCanHarvest(double hardness, ToolKind blockKind, bool needsTool, ToolKind toolKind, double speed, double seconds, bool harvest)
    {
        BlockType block = Block(hardness, blockKind, needsTool);
        ToolStats tool = Tool(toolKind, speed);
        AssertThat(BreakRules.BreakSeconds(block, tool)).IsEqualApprox(seconds, Epsilon);
        AssertThat(BreakRules.CanHarvest(block, tool)).IsEqual(harvest);
    }

    [TestCase]
    public void ZeroHardnessBreaksInstantly()
    {
        BlockType block = Block(0.0, Pickaxe, true);
        AssertThat(BreakRules.BreakSeconds(block, Tool(None, 1.0))).IsZero();
        AssertThat(BreakRules.BreakSeconds(block, Tool(Pickaxe, 4.0))).IsZero();
    }

    [TestCase]
    public void DoesNotModifyInputs()
    {
        BlockType block = Block(4.0, Pickaxe, true);
        ToolStats tool = Tool(Axe, 2.0);
        BreakRules.BreakSeconds(block, tool);
        BreakRules.CanHarvest(block, tool);
        AssertThat(block.Hardness).IsEqual(4.0);
        AssertThat(tool.Speed).IsEqual(2.0);
    }

    [TestCase]
    public void StoneByHandDropsNothing()
    {
        BlockType stone = Block(4.0, Pickaxe, true, [Drop("stone", 1, 1, 1.0)]);
        AssertThat(Describe(BreakRules.RollDrops(stone, Tool(None, 1.0), TestContent.Items, Rng()))).IsEmpty();
        AssertThat(Describe(BreakRules.RollDrops(stone, Tool(Axe, 2.0), TestContent.Items, Rng()))).IsEmpty();
    }

    [TestCase]
    public void StoneWithPickaxeDropsOneStone()
    {
        BlockType stone = Block(4.0, Pickaxe, true, [Drop("stone", 1, 1, 1.0)]);
        AssertThat(Describe(BreakRules.RollDrops(stone, Tool(Pickaxe, 2.0), TestContent.Items, Rng()))).ContainsExactly("stone x1");
    }

    [TestCase]
    public void GrassDropsDirt()
    {
        BlockType grass = BlockRegistry.GetType(BlockId.Grass);
        AssertThat(Describe(BreakRules.RollDrops(grass, Tool(None, 1.0), TestContent.Items, Rng()))).ContainsExactly("dirt x1");
    }

    [TestCase]
    public void AShovelDigsEveryKindOfEarthFaster()
    {
        ToolStats shovel = TestContent.Items.Get("stone_shovel").Tool!;
        foreach (string key in new[] { "grass", "dirt", "sand", "clay", "gravel", "snow", "mud", "farmland" })
        {
            BlockType earth = BlockRegistry.GetByKey(key);
            AssertThat(BreakRules.BreakSeconds(earth, shovel)).AppendFailureMessage(key).IsLess(BreakRules.BreakSeconds(earth, Tool(None, 1.0)));
        }
    }

    [TestCase]
    public void LeavesDropApplesAboutOneInFive()
    {
        BlockType leaves = Block(0.2, None, false, [Drop("apple", 1, 1, 0.2)]);
        SeededRandom rng = Rng();
        int apples = 0;
        for (int i = 0; i < 1000; i++)
        {
            foreach (ItemStack stack in BreakRules.RollDrops(leaves, Tool(None, 1.0), TestContent.Items, rng))
            {
                apples += stack.Count;
            }
        }
        AssertThat(apples).IsBetween(160, 240);
    }

    [TestCase]
    public void CountRangeAndZeroCount()
    {
        BlockType block = Block(1.0, None, false, [Drop("dirt", 0, 3, 1.0)]);
        SeededRandom rng = Rng();
        Dictionary<int, bool> seen = [];
        for (int i = 0; i < 200; i++)
        {
            IReadOnlyList<ItemStack> stacks = BreakRules.RollDrops(block, Tool(None, 1.0), TestContent.Items, rng);
            seen[stacks.Count == 0 ? 0 : stacks[0].Count] = true;
        }
        AssertThat(seen.Keys).AppendFailureMessage("a count of 0 must give no stack")
            .ContainsExactlyInAnyOrder(0, 1, 2, 3);
    }

    [TestCase]
    public void SameSeedSameRolls()
    {
        BlockType leaves = Block(0.2, None, false, [Drop("apple", 1, 1, 0.2)]);
        List<string> first = [];
        List<string> second = [];
        SeededRandom rngA = Rng();
        SeededRandom rngB = Rng();
        for (int i = 0; i < 50; i++)
        {
            first.Add(string.Join(", ", Describe(BreakRules.RollDrops(leaves, Tool(None, 1.0), TestContent.Items, rngA))));
            second.Add(string.Join(", ", Describe(BreakRules.RollDrops(leaves, Tool(None, 1.0), TestContent.Items, rngB))));
        }
        AssertThat(second).ContainsExactly(first.ToArray());
    }

    [TestCase]
    public void NodeHardnessFromPurity()
    {
        AssertThat(NodeBlock(NodePurity.Impure).GetHardness()).IsEqual(8.0);
        AssertThat(NodeBlock(NodePurity.Normal).GetHardness()).IsEqual(4.0);
        AssertThat(NodeBlock(NodePurity.Pure).GetHardness()).IsEqual(2.0);
    }

    // Design 11, decision 11: seconds per ore, so 2 s = 30 ore/min.
    [TestCase("node_iron_impure.tres", 4.0, 2.0)]
    [TestCase("node_iron_normal.tres", 2.0, 1.0)]
    [TestCase("node_iron_pure.tres", 1.0, 0.5)]
    [TestCase("node_stone_normal.tres", 1.0, 0.5)]
    public void NodeCycleSeconds(string file, double stonePickaxeSeconds, double steelPickaxeSeconds)
    {
        BlockType node = Registered(file);
        AssertThat(BreakRules.BreakSeconds(node, ItemTool("stone_pickaxe"))).IsEqualApprox(stonePickaxeSeconds, Epsilon);
        AssertThat(BreakRules.BreakSeconds(node, ItemTool("steel_pickaxe"))).IsEqualApprox(steelPickaxeSeconds, Epsilon);
    }

    [TestCase]
    public void NodeByHandDropsNothing()
    {
        BlockType node = Registered("node_iron_normal.tres");
        AssertThat(Describe(BreakRules.RollDrops(node, Hand(), TestContent.Items, Rng()))).IsEmpty();
        AssertThat(Describe(BreakRules.RollDrops(node, ItemTool("stone_axe"), TestContent.Items, Rng()))).IsEmpty();
        AssertThat(BreakRules.CanHarvest(node, Hand())).IsFalse();
    }

    [TestCase("node_iron_normal.tres")]
    [TestCase("node_copper_pure.tres")]
    [TestCase("node_coal_impure.tres")]
    [TestCase("node_stone_normal.tres")]
    public void NodeWithPickaxeDropsOneOre(string file)
    {
        BlockType node = Registered(file);
        StringName ore = node.Drops[0].ItemId;
        AssertThat(Describe(BreakRules.RollDrops(node, ItemTool("stone_pickaxe"), TestContent.Items, Rng())))
            .ContainsExactly($"{ore} x1");
    }

    [TestCase]
    public void RegisteredAnchors()
    {
        Dictionary<string, bool> names = [];
        foreach (BlockType type in Anchors())
        {
            names[type.Name] = true;
            string label = type.ResourcePath.GetFile();
            AssertThat(type.NeedsTool).AppendFailureMessage(label + " needs a tool").IsTrue();
            AssertThat(type.ToolKind).AppendFailureMessage(label + " needs a pickaxe").IsEqual(Pickaxe);
            AssertUnmeshedNodePart(type, label);
            AssertThat(type.Drops.Length).AppendFailureMessage(label + " drops one thing").IsEqual(1);
            Drop drop = type.Drops[0];
            AssertThat(new[] { drop.MinCount, drop.MaxCount, drop.Chance }).AppendFailureMessage(label + " drops its ore once, always")
                .ContainsExactly(1, 1, 1);
        }
        AssertThat(Anchors().Count).IsEqual(12);
        AssertThat(names.Count).AppendFailureMessage("anchor names are unique").IsEqual(12);
    }

    [TestCase]
    public void RegisteredFiller()
    {
        BlockType filler = BlockRegistry.GetType(BlockId.NodeFiller);
        AssertUnmeshedNodePart(filler, "filler");
        AssertThat(filler.Drops).IsEmpty();
        AssertThat(filler.ResourceNode).IsNull();
        AssertThat(BlockRegistry.IsNodePart(BlockId.Stone)).AppendFailureMessage("ordinary blocks are not node parts").IsFalse();
    }

    private static void AssertUnmeshedNodePart(BlockType type, string label)
    {
        AssertThat(type.IsSolid).AppendFailureMessage(label + " is solid").IsTrue();
        AssertThat(type.IsOpaque).AppendFailureMessage(label + " is see-through").IsFalse();
        AssertThat(type.IsChunkMeshed).AppendFailureMessage(label + " is not chunk-meshed").IsFalse();
        AssertThat(BlockRegistry.IsNodePart(type.Id)).AppendFailureMessage(label + " is a node part").IsTrue();
    }

    private static List<BlockType> Anchors()
    {
        List<BlockType> anchors = [];
        foreach (BlockType type in BlockRegistry.BlockTypes)
        {
            if (type.ResourceNode != null)
            {
                anchors.Add(type);
            }
        }
        return anchors;
    }

    private static BlockType NodeBlock(NodePurity purity)
    {
        ResourceNodeType resourceNode = new();
        resourceNode.Kind = "iron";
        resourceNode.Purity = purity;
        BlockType block = Block(0.0, Pickaxe, true, [Drop("iron_ore", 1, 1, 1.0)]);
        block.ResourceNode = resourceNode;
        return block;
    }

    private static BlockType Registered(string file)
    {
        BlockType? registered = BlockRegistry.BlockTypes.FirstOrDefault(type => type.ResourcePath.GetFile() == file);
        AssertThat(registered).AppendFailureMessage($"no block type in {file}").IsNotNull();
        return registered!;
    }

    private static ToolStats ItemTool(StringName itemId) => TestContent.Items.Get(itemId).Tool!;

    private static ToolStats Hand() => BlockInteractor.ToolHand;

    private static Drop Drop(StringName itemId, int minCount, int maxCount, double chance)
    {
        Drop drop = TestContent.Keep(new Drop());
        drop.ItemId = itemId;
        drop.MinCount = minCount;
        drop.MaxCount = maxCount;
        drop.Chance = chance;
        return drop;
    }

    private static SeededRandom Rng()
    {
        SeededRandom rng = new(12345);
        return rng;
    }

    private static List<string> Describe(IReadOnlyList<ItemStack> stacks)
    {
        List<string> descriptions = [];
        foreach (ItemStack stack in stacks)
        {
            descriptions.Add($"{stack.Item.Id} x{stack.Count}");
        }
        return descriptions;
    }

    private static BlockType Block(double hardness, ToolKind kind, bool needsTool, List<Drop>? drops = null)
    {
        drops ??= [];
        BlockType block = TestContent.Keep(new BlockType());
        block.Hardness = hardness;
        block.ToolKind = kind;
        block.NeedsTool = needsTool;
        block.Drops = drops.ToArray();
        return block;
    }

    private static ToolStats Tool(ToolKind kind, double speed)
    {
        ToolStats tool = TestContent.Keep(new ToolStats());
        tool.Kind = kind;
        tool.Speed = speed;
        return tool;
    }
}
