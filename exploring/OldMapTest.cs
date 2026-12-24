using GdUnit4;
using Godot;
using static GdUnit4.Assertions;

namespace VoxelTown;

[TestSuite]
[RequireGodotRuntime]
public class OldMapTest
{
    private static readonly Vector3I NearChest = new(50, 1, 0);
    private static readonly Vector3I FarChest = new(90, 1, 0);

    private BlockSketch _blocks = null!;
    private OldMap _map = null!;

    [BeforeTest]
    public void BeforeTest()
    {
        Landmark house = GD.Load<Landmark>("res://world/generation/landmarks/data/ruined_house.tres");
        LandmarkPlan withoutChest = new(house, new Vector3I(10, 1, 0));
        _blocks = new BlockSketch();
        LandmarkPlan[] ruins = [withoutChest, PlanRuin(NearChest), PlanRuin(FarChest)];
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
    public void LeadsToTheNearestChestThatNobodyOpened()
    {
        _map.FindNext(Vector3I.Zero);
        AssertThat(_map.Mark).IsEqual(new MapMark("Ruined house", NearChest));
        _blocks.RemoveBlock(NearChest);
        _map.FindNext(NearChest);
        AssertThat(_map.Mark!.Chest).IsEqual(FarChest);
        _blocks.RemoveBlock(FarChest);
        _map.FindNext(FarChest);
        AssertThat(_map.Mark).IsNull();
    }

    [TestCase]
    public void IsTheSameAfterASave()
    {
        MapMark mark = new("Ruined house", FarChest);
        AssertThat(MapMark.Import(Json.ParseString(Json.Stringify(mark.Export())).AsGodotDictionary())).IsEqual(mark);
    }

    [TestCase]
    public void TheArrowTurnsAsThePlayerWouldHaveTo()
    {
        AssertThat(OldMapPanel.GetTurn(Vector3.Forward, new Vector3(0.0f, 30.0f, -5.0f))).IsEqualApprox(0.0f, 0.01f);
        AssertThat(OldMapPanel.GetTurn(Vector3.Forward, Vector3.Right)).IsEqualApprox(Mathf.Pi / 2.0f, 0.01f);
        AssertThat(OldMapPanel.GetTurn(Vector3.Right, Vector3.Forward)).IsEqualApprox(-Mathf.Pi / 2.0f, 0.01f);
    }
}
