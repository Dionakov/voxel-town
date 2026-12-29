using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using GdUnit4;
using Godot;
using static GdUnit4.Assertions;

namespace VoxelTown;

[TestSuite]
[RequireGodotRuntime]
public class DesignBookTest
{
    [TestCase]
    public void NamesFillTheGaps()
    {
        BuildingType home = BuildingInspector.LoadTypes().Single(type => type.Name == "Home");
        DesignBook book = new();
        BuildingDesign first = MakeDesign(book.MakeName(home));
        book.Add(first);
        book.Add(MakeDesign(book.MakeName(home)));
        AssertThat(book.All.Select(design => design.Name)).ContainsExactly("Home 1", "Home 2");
        book.Remove(first);
        AssertThat(book.MakeName(home)).IsEqual("Home 1");
    }

    [TestCase]
    public void CategoriesAreInAlphabeticalOrder()
    {
        DesignBook book = new();
        book.Add(MakeDesign("Watermill") with { Category = "Mill" });
        book.Add(MakeDesign("Cottage") with { Category = "Home" });
        book.Add(MakeDesign("Windmill") with { Category = "Mill" });
        AssertThat(book.ByCategory.Select(group => $"{group.Key}: {string.Join(", ", group.Select(design => design.Name))}"))
            .ContainsExactly("Home: Cottage", "Mill: Watermill, Windmill");
    }

    [TestCase]
    public void ARenamedDesignKeepsItsPlace()
    {
        DesignBook book = new();
        BuildingDesign first = MakeDesign("Home 1");
        book.Add(first);
        book.Add(MakeDesign("Home 2"));
        book.Replace(first, first with { Name = "Cottage" });
        AssertThat(book.All.Select(design => design.Name)).ContainsExactly("Cottage", "Home 2");
    }

    [TestCase]
    public void DesignsComeBackFromASave()
    {
        BuildingDesign design = MakeDesign("Home 1") with { Category = "Small homes" };
        BuildingDesign loaded = TestSave.Reload(new DesignBookState([design])).Designs.Single();
        AssertThat(loaded with { Blocks = design.Blocks }).IsEqual(design);
        AssertThat(loaded.Blocks.Count).IsEqual(design.Blocks.Count);
        AssertThat(design.Blocks.All(entry => loaded.Blocks[entry.Key] == entry.Value)).IsTrue();
    }

    [TestCase]
    public void ADesignWithTooFewBlocksIsRefused()
    {
        string json = SaveJson.Write(MakeDesign("Home 1")).Replace("-1,", "");
        AssertThrown(() => SaveJson.Read<BuildingDesign>(json)).IsInstanceOf<JsonException>();
    }

    [TestCase]
    public void ADesignWithAnImpossibleSizeIsRefused()
    {
        string json = SaveJson.Write(MakeDesign("Home 1"));
        AssertThrown(() => SaveJson.Read<BuildingDesign>(json.Replace("\"x\": 2", "\"x\": 2000000000"))).IsInstanceOf<JsonException>();
        AssertThrown(() => SaveJson.Read<BuildingDesign>(json.Replace("\"x\": 2", "\"x\": -2").Replace("\"y\": 3", "\"y\": -3"))).IsInstanceOf<JsonException>();
    }

    private static BuildingDesign MakeDesign(string name) => new(name, "bed", new Vector3I(2, 3, 4), Depth: 1, new Dictionary<Vector3I, BlockType>
    {
        [new Vector3I(0, 0, 0)] = BlockRegistry.GetByKey("planks"),
        [new Vector3I(1, 1, 3)] = BlockRegistry.GetByKey("bed"),
        [new Vector3I(1, 2, 3)] = BlockRegistry.GetByKey("air"),
    });
}
