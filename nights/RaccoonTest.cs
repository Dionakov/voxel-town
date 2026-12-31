using System;
using System.Collections.Generic;
using GdUnit4;
using Godot;
using static GdUnit4.Assertions;

namespace VoxelTown;

[TestSuite]
[RequireGodotRuntime]
public class RaccoonTest
{
    private const double TickSeconds = 1.0 / 60.0;
    private static readonly Vector3I Den = new(15, 1, 0);

    private TestTown _town = null!;
    private Raccoon _raccoon = null!;

    [BeforeTest]
    public void BeforeTest() => _town = new TestTown();

    [AfterTest]
    public void AfterTest()
    {
        _town.Free();
        _raccoon.Free();
    }

    [TestCase]
    public void ItTakesOneArmfulOfWhatThereIsMostOfAndLeaves()
    {
        _town.Give("planks", 30);
        _town.Give("bread", 5);
        Send();
        AssertThat(_raccoon.IsGone).IsTrue();
        AssertThat(_raccoon.Loot!.Item.Id.ToString()).IsEqual("planks");
        AssertThat(_raccoon.Loot.Count).IsEqual(Raccoon.Armful);
        AssertThat(_town.CountStock("planks")).IsEqual(30 - Raccoon.Armful);
        AssertThat(_raccoon.Cell).IsEqual(Den);
    }

    [TestCase]
    public void ItCannotTakeAnythingBehindADoor()
    {
        // The home has no window, and its door is the only way in.
        _town.Blocks.Set(TestTown.ChestCell, "air");
        Vector3I bed = new(-10, 1, -10);
        _town.Blocks.BuildHome(bed);
        Vector3I chest = bed + new Vector3I(2, 0, 0);
        _town.Blocks.Set(chest, Chests.BlockKey);
        _town.Town.Chests.Find(chest)!.Add(TestContent.Items.Get("planks"), 30);
        Send();
        AssertThat(_raccoon.IsGone).IsTrue();
        AssertThat(_raccoon.Loot).IsNull();
        AssertThat(_town.CountStock("planks")).IsEqual(30);
    }

    [TestCase]
    public void ItKeepsStealingWhileSomebodyHitsIt()
    {
        _town.Give("planks", 30);
        Villager villager = _town.AddWorker(Jobs.None);
        Send(tick =>
        {
            if (_raccoon.Loot == null && tick % 60 == 0)
            {
                _raccoon.TakeHit(0.1, villager.Worker);
            }
        });
        AssertThat(_raccoon.Loot!.Count).IsEqual(Raccoon.Armful);
    }

    [TestCase]
    public void ItLeavesWhenTheChestsAreEmpty()
    {
        Send();
        AssertThat(_raccoon.IsGone).IsTrue();
        AssertThat(_raccoon.Loot).IsNull();
    }

    /// <summary>Lets a raccoon do what it wants until it is gone, or for two minutes.</summary>
    /// <param name="act">Called before each tick, with its number.</param>
    private void Send(Action<int>? act = null)
    {
        WalkGrid grid = WalkGrid.Over(_town.Blocks, canOpenDoors: false);
        _raccoon = new Raccoon(grid, new Pathfinder(grid), _town.Town.Chests, Den, new HashSet<Vector3I>(), () => []);
        for (int tick = 0; tick < 120.0 / TickSeconds && !_raccoon.IsGone; tick++)
        {
            if (_raccoon.NeedsPath)
            {
                _raccoon.FindPath(200);
            }
            act?.Invoke(tick);
            _raccoon.Tick(TickSeconds);
        }
    }
}
