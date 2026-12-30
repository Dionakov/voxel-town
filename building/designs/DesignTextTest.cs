using System.Collections.Generic;
using System.Linq;
using GdUnit4;
using Godot;
using static GdUnit4.Assertions;

namespace VoxelTown;

[TestSuite]
[RequireGodotRuntime]
public class DesignTextTest
{
    private static readonly IReadOnlyList<BuildingType> Types = BuildingInspector.LoadTypes();

    [TestCase]
    public void ASharedDesignIsTheSame()
    {
        BuildingDesign design = MakeDesign();
        BuildingDesign? read = Read($"  {DesignText.Write(design)}\n");
        AssertThat(read! with { Blocks = design.Blocks }).IsEqual(design);
        AssertThat(design.Blocks.All(entry => read.Blocks[entry.Key] == entry.Value)).IsTrue();
    }

    [TestCase]
    public void APartOfABuildingCanBeSharedToo()
    {
        BuildingDesign part = MakeDesign() with { SpecialBlock = BuildingDesign.PartKey };
        AssertThat(Share(part)).IsNotNull();
        AssertThat(Share(part with { Blocks = new Dictionary<Vector3I, BlockType>() })).IsNull();
    }

    [TestCase]
    public void ATypicalHomeFitsInAChatMessage()
    {
        BlockBox box = new(Vector3I.Zero, new Vector3I(9, 6, 9));
        string[] keys = ["planks", "stone_bricks", "air", "air", "air"];
        Dictionary<Vector3I, BlockType> blocks = box.Cells.ToDictionary(cell => cell, cell => BlockRegistry.GetByKey(keys[(cell.X * 7 + cell.Y * 3 + cell.Z) % keys.Length]));
        string text = DesignText.Write(MakeDesign() with { Size = box.Size, Blocks = blocks });
        AssertThat(text.Length).IsLess(2000);
    }

    [TestCase]
    public void AnotherTextIsNotADesign()
    {
        string text = DesignText.Write(MakeDesign());
        string[] others = ["", "Hello", "VoxelTownDesign:", "VoxelTownDesign:%%%", "VoxelTownDesign:SGVsbG8=", text[..(text.Length / 2)]];
        foreach (string other in others)
        {
            AssertThat(Read(other)).OverrideFailureMessage($"This was read as a design: {other}").IsNull();
        }
    }

    [TestCase]
    public void ADesignThatVillagersCannotBuildIsRefused()
    {
        BuildingDesign design = MakeDesign();
        AssertThat(Share(design)).IsNotNull();
        AssertThat(Share(design with { SpecialBlock = "paving" })).IsNull();
        AssertThat(Share(design with { SpecialBlock = "oven" })).IsNull();
        AssertThat(Share(design with { Depth = 9 })).IsNull();
        AssertThat(Share(design with { Name = new string('a', 1000) })).IsNull();
        BlockType node = BlockRegistry.BlockTypes.First(type => type.ResourceNode != null);
        AssertThat(Share(Add(design, Vector3I.Zero, node))).IsNull();
        AssertThat(Share(Add(design, Vector3I.Zero, BlockRegistry.GetByKey("door")))).AppendFailureMessage("half a door").IsNull();
        AssertThat(Share(Add(design, new Vector3I(1, 1, 3), BlockRegistry.GetByKey("bed_head")))).AppendFailureMessage("a pillow in another direction").IsNull();
    }

    private static BuildingDesign Add(BuildingDesign design, Vector3I cell, BlockType type) =>
        design with { Blocks = new Dictionary<Vector3I, BlockType>(design.Blocks) { [cell] = type } };

    private static BuildingDesign? Share(BuildingDesign design) => Read(DesignText.Write(design));

    private static BuildingDesign? Read(string text) => DesignText.Read(text, TestContent.Items, Types);

    private static BuildingDesign MakeDesign() => new("Small home", "bed", new Vector3I(2, 3, 4), Depth: 1, new Dictionary<Vector3I, BlockType>
    {
        [new Vector3I(0, 0, 0)] = BlockRegistry.GetByKey("planks"),
        [new Vector3I(0, 1, 3)] = BlockRegistry.GetTurned(BlockRegistry.GetByKey("bed"), 1),
        [new Vector3I(1, 1, 3)] = BlockRegistry.GetTurned(BlockRegistry.GetByKey("bed_head"), 1),
        [new Vector3I(1, 2, 3)] = BlockRegistry.GetByKey("air"),
    })
    {
        Category = "Home",
    };
}
