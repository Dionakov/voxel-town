using System.Collections.Generic;
using System.Linq;
using GdUnit4;
using Godot;
using static GdUnit4.Assertions;

namespace VoxelTown;

[TestSuite]
[RequireGodotRuntime]
public class FixturesTest
{
    private static readonly Vector3I Spot = new(-20, 5, 33);

    private BlockSketch _blocks = null!;
    private Fixtures _fixtures = null!;

    [BeforeTest]
    public void BeforeTest()
    {
        _blocks = new BlockSketch();
        _fixtures = new Fixtures(WorldEdits.None, _blocks.GetBlock);
        _blocks.BlockChanged += _fixtures.OnBlockChanged;
    }

    [TestCase]
    public void ItKnowsWhatIsPutDownAndTakenAway()
    {
        List<Vector3I> removed = [];
        _fixtures.Removed += removed.Add;
        _blocks.Set(Spot, "bed");
        AssertThat(_fixtures.Find("bed")).ContainsExactly(Spot);
        _blocks.Set(Spot, "table");
        AssertThat(_fixtures.Find("bed")).IsEmpty();
        AssertThat(_fixtures.Find("table")).ContainsExactly(Spot);
        _blocks.RemoveBlock(Spot);
        AssertThat(_fixtures.All.Any()).IsFalse();
        AssertThat(removed).ContainsExactly(Spot, Spot);
    }

    [TestCase]
    public void AFixtureThatIsOnlyTurnedIsNotTakenAway()
    {
        bool isRemoved = false;
        _blocks.Set(Spot, "chest");
        _fixtures.Removed += _ => isRemoved = true;
        _blocks.SetBlock(Spot, BlockRegistry.GetTurned(BlockRegistry.GetByKey("chest"), 1).Id);
        AssertThat(isRemoved).IsFalse();
        AssertThat(_fixtures.Find("chest")).ContainsExactly(Spot);
    }

    [TestCase]
    public void OrdinaryBlocksAreNotFixtures()
    {
        _blocks.Set(Spot, "planks");
        AssertThat(_fixtures.All.Any()).IsFalse();
    }

    [TestCase]
    public void APartFollowsOnlyItsPlaces()
    {
        Vector3I east = new(5, 0, 0);
        Vector3I west = new(-5, 0, 0);
        _blocks.Set(east, "bed");
        Fixtures part = _fixtures.CreatePart(position => position.X > 0);
        _blocks.Set(west, "bed");
        _blocks.Set(east + Vector3I.Up, "table");
        AssertThat(part.All.Select(entry => entry.Key)).ContainsExactlyInAnyOrder(east, east + Vector3I.Up);
        _blocks.RemoveBlock(east);
        AssertThat(part.All.Select(entry => entry.Key)).ContainsExactly(east + Vector3I.Up);
    }

    [TestCase]
    public void WhatAPartGivesUpStaysInTheWorld()
    {
        _blocks.Set(Spot, "bed");
        Fixtures part = _fixtures.CreatePart(_ => true);
        part.GiveUp(_ => true);
        AssertThat(part.All.Any()).IsFalse();
        AssertThat(_fixtures.Find("bed")).ContainsExactly(Spot);
    }

    [TestCase]
    public void FixturesOfALoadedWorldAreKnownFromTheStart()
    {
        BlockId bed = BlockRegistry.GetByKey("bed").Id;
        WorldEdits edits = WorldEdits.None.With(WorldCoords.BlockToChunk(Spot), WorldCoords.BlockToLocal(Spot), bed);
        AssertThat(new Fixtures(edits, _blocks.GetBlock).Find("bed")).ContainsExactly(Spot);
    }
}
