using GdUnit4;
using Godot;
using static GdUnit4.Assertions;

namespace VoxelTown;

[TestSuite]
[RequireGodotRuntime]
public class ChimneyTest
{
    private static readonly Vector3I Fire = new(3, 10, -2);

    private BlockSketch _blocks = null!;

    [BeforeTest]
    public void BeforeTest()
    {
        _blocks = new BlockSketch();
        _blocks.Set(Fire, "fireplace");
    }

    [TestCase]
    public void SmokeStartsRightAboveAFireInTheOpen() =>
        AssertThat(Chimney.FindTop(_blocks, Fire)).IsEqual(Fire + Vector3I.Up);

    [TestCase]
    public void SmokeComesOutAboveTheHighestBlockOverTheFire()
    {
        _blocks.Set(Fire + 3 * Vector3I.Up, "planks");
        _blocks.Set(Fire + 7 * Vector3I.Up, "roof_tiles");

        AssertThat(Chimney.FindTop(_blocks, Fire)).IsEqual(Fire + 8 * Vector3I.Up);
    }

    [TestCase]
    public void BlocksBesideTheFireDontMatter()
    {
        _blocks.Set(Fire + 5 * Vector3I.Up + Vector3I.Right, "planks");

        AssertThat(Chimney.FindTop(_blocks, Fire)).IsEqual(Fire + Vector3I.Up);
    }
}
