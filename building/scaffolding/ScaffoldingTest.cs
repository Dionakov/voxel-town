using System.Linq;
using GdUnit4;
using Godot;
using static GdUnit4.Assertions;

namespace VoxelTown;

[TestSuite]
[RequireGodotRuntime]
public class ScaffoldingTest
{
    private static readonly Vector3I Foot = new(3, 1, 0);
    private static readonly Vector3 Eyes = new(0.5f, 2.6f, 0.5f);

    private BlockSketch _blocks = null!;

    [BeforeTest]
    public void BeforeTest()
    {
        _blocks = new BlockSketch();
        _blocks.Fill(new Vector3I(-5, 0, -5), new Vector3I(5, 0, 5), "grass");
    }

    [TestCase(-0.8f, 1)]
    [TestCase(0.0f, 2)]
    [TestCase(1.0f, 5)]
    [TestCase(1000.0f, 32)]
    public void TheColumnReachesUpToWhereThePlayerLooks(float slope, int height) =>
        AssertThat(Scaffolding.ChooseHeight(Eyes, new Vector3(1.0f, slope, 0.0f).Normalized(), Foot)).IsEqual(height);

    [TestCase]
    public void AColumnAtThePlayersFeetCanBeLow() =>
        AssertThat(Scaffolding.ChooseHeight(Eyes, new Vector3(0.6f, 0.8f, 0.0f), new Vector3I(0, 1, 0))).IsEqual(4);

    [TestCase]
    public void AColumnStopsBelowACeiling()
    {
        _blocks.Set(Foot, "tall_grass");
        _blocks.Set(Foot + 3 * Vector3I.Up, "planks");
        AssertThat(Scaffolding.ListFree(_blocks, Foot, height: 9).Count).IsEqual(3);
        AssertThat(Scaffolding.ListFree(_blocks, Foot, height: 2).Count).IsEqual(2);
        _blocks.Set(Foot, "water");
        AssertThat(Scaffolding.ListFree(_blocks, Foot, height: 9)).IsEmpty();
    }

    [TestCase]
    public void EveryBlockOfAColumnLeadsToTheWholeColumn()
    {
        Vector3I top = Foot + 3 * Vector3I.Up;
        _blocks.Fill(Foot, top, "scaffolding");
        _blocks.Fill(Foot + Vector3I.Right, top + Vector3I.Right, "scaffolding");
        foreach (Vector3I cell in new[] { Foot, Foot + Vector3I.Up, top })
        {
            AssertThat(Scaffolding.FindColumn(_blocks, cell)).ContainsExactlyInAnyOrder(BlockSketch.ListBox(Foot, top).ToArray());
        }
    }
}
