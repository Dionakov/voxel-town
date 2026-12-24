using System.Linq;
using GdUnit4;
using Godot;
using static GdUnit4.Assertions;

namespace VoxelTown;

[TestSuite]
[RequireGodotRuntime]
public class DebugSettlementTest
{
    private static readonly Vector3I Center = new(0, 1, 0);

    private TestTown _town = null!;

    [BeforeTest]
    public void BuildSettlement()
    {
        _town = new TestTown();
        new DebugSettlement(_town.Blocks, _town.Towns, TestContent.Items, Center).Build();
    }

    [AfterTest]
    public void FreeTown() => _town.Free();

    [TestCase]
    public void EveryBuildingIsFinished()
    {
        string[] unfinished = _town.Town.Buildings.ListAll().Where(found => !found.Report.IsValid).Select(found => found.Report.Type.Name).ToArray();
        AssertThat(unfinished).IsEmpty();
        AssertThat(_town.Town.Buildings.ListAll().Select(found => found.Report.Type).Distinct().Count()).IsEqual(BuildingInspector.LoadTypes().Count);
        AssertThat(_town.Town.Buildings.ListComfortable("bed").Any()).IsTrue();
    }

    [TestCase]
    public void EverybodyFindsABedAndHasAJob()
    {
        _town.Town.Recruiter.Tick(10.0);
        AssertThat(_town.Villagers.Count).IsEqual(DebugSettlement.VillagerCount);
        AssertThat(_town.Villagers.All.All(villager => villager.Bed != null && villager.Worker.Job != Jobs.None)).IsTrue();
        AssertThat(_town.Town.Crews.CountForemen()).IsEqual(_town.Town.Crews.Types.Count);
    }

    [TestCase]
    public void MachinesRun()
    {
        Vector3I millstone = _town.Town.Fixtures.Find("millstone").Single();
        Vector3I minecart = _town.Town.Fixtures.Find(Rails.MinecartKey).Single();
        AssertThat(_town.Town.Machines.GetSpeedRatio(millstone, "millstone")).IsGreater(1.0);
        AssertThat(_town.Towns.Rails.FindRoute(minecart) != null).IsTrue();
    }
}
