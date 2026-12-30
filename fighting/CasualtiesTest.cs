using System.Collections.Generic;
using System.Linq;
using GdUnit4;
using Godot;
using static GdUnit4.Assertions;

namespace VoxelTown;

[TestSuite]
[RequireGodotRuntime]
public class CasualtiesTest
{
    private const double DeadlyDamage = 200.0;
    private static readonly Vector3I Bed = new(-10, 1, -10);

    private readonly List<string> _said = [];
    private TestTown _town = null!;

    [BeforeTest]
    public void BeforeTest()
    {
        _said.Clear();
        _town = new TestTown();
        _town.Town.Casualties.Said += _said.Add;
    }

    [AfterTest]
    public void AfterTest() => _town.Free();

    [TestCase]
    public void SomebodyKnockedDownIsHelpedUpAndRestsInBed()
    {
        _town.Blocks.BuildHome(Bed);
        Villager hurt = _town.AddWorker("Miner", Bed);
        _town.AddWorker(Jobs.None);
        hurt.Worker.Health.Hit(DeadlyDamage);
        TickFor(1.0);
        AssertThat(_said.Single()).StartsWith("Ada is knocked down!");
        AssertThat(hurt.IsFree).IsFalse();
        TickFor(15.0);
        AssertThat(hurt.Worker.Health.IsDown).IsFalse();
        TickFor(15.0);
        AssertThat(hurt.Worker.CurrentStep).IsInstanceOf<RestStep>();
        AssertThat(hurt.Cell.DistanceTo(Bed)).IsLess(3.0f);
        TickFor(9.0 * 60.0);
        AssertThat(hurt.Worker.Health.NeedsRest).IsFalse();
        AssertThat(hurt.Worker.CurrentStep is RestStep).IsFalse();
    }

    [TestCase]
    public void SomebodyWithoutHelpDiesAndTheirToolGoesBackToAChest()
    {
        Villager hurt = _town.AddWorker("Miner");
        Vector3I cell = hurt.Cell;
        hurt.Worker.Health.Hit(DeadlyDamage);
        TickFor(Health.SecondsUntilDeath - 5.0);
        AssertThat(_town.Villagers.Count).IsEqual(1);
        TickFor(10.0);
        AssertThat(_town.Villagers.Count).IsEqual(0);
        AssertThat(_town.CountStock("stone_pickaxe")).IsEqual(1);
        AssertThat(_town.Blocks.GetKey(cell)).IsEqual(Casualties.GravestoneKey);
        AssertThat(_town.Town.Casualties.Graves[cell]).IsEqual("Here lies Ada");
        AssertThat(_said.Last()).StartsWith("Ada has died");
        _town.Blocks.Set(cell, "air");
        AssertThat(_town.Town.Casualties.Graves).IsEmpty();
    }

    private void TickFor(double seconds)
    {
        for (int second = 0; second < seconds; second++)
        {
            _town.TickFor(1.0);
            _town.Town.Casualties.Tick();
        }
    }
}
