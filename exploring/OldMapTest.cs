using GdUnit4;
using Godot;
using static GdUnit4.Assertions;

namespace VoxelTown;

[TestSuite]
[RequireGodotRuntime]
public class OldMapTest
{
    private static readonly Vector3I NearChest = new(OldMap.MinDistance - 10, 1, 0);
    private static readonly Vector3I FarChest = new(OldMap.MinDistance + 40, 1, 0);
    private static readonly Vector3I FartherChest = new(OldMap.MinDistance + 90, 1, 0);

    private BlockSketch _blocks = null!;
    private OldMap _map = null!;

    [BeforeTest]
    public void BeforeTest()
    {
        Landmark house = GD.Load<Landmark>("res://world/generation/landmarks/data/ruined_house.tres");
        LandmarkPlan withoutChest = new(house, new Vector3I(10, 1, 0));
        _blocks = new BlockSketch();
        LandmarkPlan[] ruins = [withoutChest, PlanRuin(NearChest), PlanRuin(FarChest), PlanRuin(FartherChest)];
        _map = new OldMap(_ => ruins, _blocks);

        LandmarkPlan PlanRuin(Vector3I chest)
        {
            LandmarkPlan plan = new(house, chest);
            plan.PutOldChest(chest);
            _blocks.FillNaturally(chest, chest, OldChests.BlockKey);
            return plan;
        }
    }

    [TestCase]
    public void LeadsToTheNearestFarChestThatNobodyOpened()
    {
        _map.MarkFarChest(Vector3I.Zero);
        AssertThat(_map.Mark).IsEqual(new MapMark("Ruined house", FarChest));
        _blocks.RemoveBlock(FarChest);
        _map.MarkFarChest(Vector3I.Zero);
        AssertThat(_map.Mark!.Chest).IsEqual(FartherChest);
        _blocks.RemoveBlock(FartherChest);
        _map.MarkFarChest(Vector3I.Zero);
        AssertThat(_map.Mark).IsNull();
    }

    [TestCase]
    public void IsTheSameAfterASave()
    {
        MapMark mark = new("Ruined house", FarChest);
        AssertThat(TestSave.Reload(mark)).IsEqual(mark);
    }

    [TestCase]
    public void TheArrowTurnsAsThePlayerWouldHaveTo()
    {
        AssertThat(WayRow.GetTurn(Vector3.Forward, new Vector3(0.0f, 30.0f, -5.0f))).IsEqualApprox(0.0f, 0.01f);
        AssertThat(WayRow.GetTurn(Vector3.Forward, Vector3.Right)).IsEqualApprox(Mathf.Pi / 2.0f, 0.01f);
        AssertThat(WayRow.GetTurn(Vector3.Right, Vector3.Forward)).IsEqualApprox(-Mathf.Pi / 2.0f, 0.01f);
    }
}
