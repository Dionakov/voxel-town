using GdUnit4;
using Godot;
using static GdUnit4.Assertions;

namespace VoxelTown;

[TestSuite]
[RequireGodotRuntime]
public class CopyPlanTest
{
    private BlockSketch _blocks = null!;
    private CopyPlan _plan = null!;

    [BeforeTest]
    public void BeforeTest()
    {
        _blocks = new BlockSketch();
        _blocks.FillNaturally(new Vector3I(-5, -1, -5), new Vector3I(10, 0, 10), "grass");
        _plan = new CopyPlan(new DesignCopier(_blocks, TestContent.Items), () => "Part 1");
    }

    [TestCase]
    public void CopiesAWallFromItsTwoEnds()
    {
        _blocks.Fill(new Vector3I(0, 1, 0), new Vector3I(4, 3, 0), "planks");
        ConstructionSite copy = _plan.Plan(_plan.MakeBox(new Vector3I(-1, 0, 1), new Vector3I(5, 0, -1), _plan.StartHeight))!;
        AssertThat(copy.Origin).IsEqual(new Vector3I(0, 1, 0));
        AssertThat(copy.Design.Size).IsEqual(new Vector3I(5, 3, 1));
        AssertThat(copy.Design.Depth).IsEqual(0);
        AssertThat(copy.Design.Name).IsEqual("Part 1");
    }

    [TestCase]
    public void TheHeightCountsFromTheHigherCorner()
    {
        BlockBox box = _plan.MakeBox(new Vector3I(4, 3, 0), new Vector3I(0, 1, 0), 2);
        AssertThat(box.First).IsEqual(new Vector3I(0, 1, 0));
        AssertThat(box.Last).IsEqual(new Vector3I(4, 5, 0));
    }

    [TestCase]
    public void UntouchedGroundIsNotCopied() =>
        AssertThat(_plan.Plan(_plan.MakeBox(new Vector3I(-1, 0, 1), new Vector3I(5, 0, -1), 3)) == null).IsTrue();
}
