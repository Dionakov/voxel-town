using System.Linq;
using GdUnit4;
using Godot;
using static GdUnit4.Assertions;

namespace VoxelTown;

[TestSuite]
[RequireGodotRuntime]
public class HomeLifeTest
{
    private static readonly Vector3I Bed = new(-10, 1, 2);
    private const int MetersBetweenHomes = 6;

    private TestTown _town = null!;

    [BeforeTest]
    public void BeforeTest()
    {
        _town = new TestTown();
        _town.Blocks.BuildHome(Bed);
    }

    [AfterTest]
    public void FreeTown() => _town.Free();

    [TestCase]
    public void TheLevelOfTheHomeDecides()
    {
        AssertThat(Rate().Points).IsEqual(1);
        AssertThat(Rate().SpeedRatio).IsEqualApprox(1.0, 0.001);
        _town.Blocks.RemoveBlock(Bed + new Vector3I(2, 0, 2));
        AssertThat(Rate().Points).AppendFailureMessage("without a table").IsEqual(0);
        AssertThat(Rate().SpeedRatio).IsEqualApprox(0.9, 0.001);
    }

    [TestCase]
    public void NeighborsInOtherHomesMakePeopleHappier()
    {
        _town.AddWorker(Jobs.None, bed: Bed);
        AddNeighbors(3);
        AssertThat(Rate().Points).IsEqual(1);
        AddNeighbors(1, firstHome: 3);
        AssertThat(Rate().Points).IsEqual(2);
        AssertThat(Rate().Causes.Select(cause => cause.Text)).Contains("Neighbors: 4 within 24 blocks");
        _town.Blocks.RemoveBlock(Bed + new Vector3I(2, 0, 2));
        AssertThat(Rate().Points).AppendFailureMessage("neighbors don't make up for a bad home").IsEqual(0);
    }

    [TestCase]
    public void WorkstationsNearbyMakeNoise()
    {
        Vector3I street = Bed + 8 * Vector3I.Right;
        _town.Blocks.Set(street, "anvil");
        _town.Blocks.Set(street + Vector3I.Right, "oven");
        _town.Blocks.Set(street + 3 * Vector3I.Right, "millstone");
        AssertThat(Rate().Points).IsEqual(1);
        _town.Blocks.Set(street + 2 * Vector3I.Right, "carpentry_bench");
        AssertThat(Rate().Points).IsEqual(0);
        AssertThat(Rate().Causes.Select(cause => cause.Text)).Contains("Noise: 4 workstations within 24 blocks");
        _town.Blocks.RemoveBlock(street);
        _town.Blocks.Set(Bed + 25 * Vector3I.Right, "anvil");
        AssertThat(Rate().Points).AppendFailureMessage("too far to be heard").IsEqual(1);
    }

    [TestCase]
    public void VillagersKnowHowHappyTheyAre()
    {
        Villager settled = _town.AddWorker(Jobs.None, bed: Bed);
        Villager homeless = _town.AddWorker(Jobs.None);
        TickHomeLife();
        AssertThat(settled.Worker.Happiness!.Points).IsEqual(1);
        AssertThat(settled.Worker.WorkSpeed).IsEqualApprox(1.0, 0.001);
        AssertThat(homeless.Worker.Happiness).IsEqual(Happiness.WithoutHome);
        AssertThat(homeless.Worker.WorkSpeed).IsEqualApprox(0.9, 0.001);
        _town.Blocks.IsEverythingLoaded = false;
        _town.Town.Buildings.OnBlockChanged(Bed);
        TickHomeLife();
        AssertThat(settled.Worker.Happiness!.Points).AppendFailureMessage("nobody can check from far away").IsEqual(1);
    }

    private void AddNeighbors(int count, int firstHome = 0)
    {
        foreach (int home in Enumerable.Range(firstHome, count))
        {
            _town.AddWorker(Jobs.None, bed: Bed + (home + 1) * MetersBetweenHomes / 2 * Vector3I.Back);
        }
    }

    private void TickHomeLife()
    {
        foreach (Villager _ in _town.Villagers.All)
        {
            _town.Town.HomeLife.Tick();
        }
    }

    private Happiness Rate() => _town.Town.HomeLife.Inspect(Bed)!;
}
