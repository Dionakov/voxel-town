using System.Linq;
using GdUnit4;
using Godot;
using static GdUnit4.Assertions;

namespace VoxelTown;

[TestSuite]
[RequireGodotRuntime]
public class FarmlandTest
{
    private static readonly Vector3I Soil = new(3, 0, 3);
    private BlockSketch _blocks = null!;

    [BeforeTest]
    public void BeforeTest()
    {
        _blocks = new BlockSketch();
        _blocks.Fill(Vector3I.Zero, new Vector3I(10, 0, 10), "grass");
    }

    [TestCase]
    public void AHoeTurnsGrassIntoFarmlandAndRemovesTheWildPlant()
    {
        _blocks.Set(Soil + Vector3I.Up, "tall_grass");
        AssertThat(Farmland.Till(_blocks, Soil)).IsTrue();
        AssertThat(_blocks.GetKey(Soil)).IsEqual("farmland");
        AssertThat(_blocks.GetKey(Soil + Vector3I.Up)).IsEqual("air");
    }

    [TestCase]
    public void OnlyOpenSoilBecomesFarmland()
    {
        _blocks.Set(Soil + Vector3I.Up, "planks");
        AssertThat(Farmland.Till(_blocks, Soil)).IsFalse();
        AssertThat(Farmland.Till(_blocks, Soil + Vector3I.Up)).IsFalse();
        AssertThat(_blocks.GetKey(Soil)).IsEqual("grass");
    }

    [TestCase]
    public void TheFirstSeedChoosesTheCropOfTheWholeField()
    {
        Vector3I higher = Soil + new Vector3I(2, 1, 0);
        Vector3I apart = Soil + new Vector3I(0, 0, 3);
        _blocks.Set(higher, "dirt");
        Till(Soil, Soil + Vector3I.Right, higher, apart);
        Farmland.ChooseCrop(_blocks, Soil, "wheat_seeds");
        AssertThat(new[] { Soil, Soil + Vector3I.Right, higher, apart }.Select(cell => _blocks.GetKey(cell).ToString()))
            .ContainsExactly("wheat_farmland", "wheat_farmland", "wheat_farmland", "farmland");
        Farmland.ChooseCrop(_blocks, higher, "apple_seeds");
        AssertThat(_blocks.GetKey(Soil)).IsEqual("apple_farmland");
    }

    [TestCase]
    public void NewFarmlandJoinsTheFieldBesideIt()
    {
        Till(Soil);
        Farmland.ChooseCrop(_blocks, Soil, "apple_seeds");
        Till(Soil + Vector3I.Back);
        AssertThat(_blocks.GetKey(Soil + Vector3I.Back)).IsEqual("apple_farmland");
    }

    [TestCase]
    public void ATreeSeedDoesNotChooseACrop()
    {
        Till(Soil);
        Farmland.ChooseCrop(_blocks, Soil, "tree_seeds");
        AssertThat(_blocks.GetKey(Soil)).IsEqual("farmland");
    }

    private void Till(params Vector3I[] cells)
    {
        foreach (Vector3I cell in cells)
        {
            Farmland.Till(_blocks, cell);
        }
    }
}
