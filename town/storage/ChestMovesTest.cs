using GdUnit4;
using static GdUnit4.Assertions;

namespace VoxelTown;

[TestSuite]
[RequireGodotRuntime]
public class ChestMovesTest
{
    private readonly ItemDefinition _log = TestContent.Items.Get("log");
    private readonly ItemDefinition _apple = TestContent.Items.Get("apple");
    private readonly ItemDefinition _axe = TestContent.Items.Get("stone_axe");
    private Inventory _inventory = null!;
    private Chest _chest = null!;
    private ChestMoves _moves = null!;

    [BeforeTest]
    public void BeforeTest()
    {
        _inventory = new Inventory(TestContent.Items);
        _chest = new Chest();
        _moves = new ChestMoves(_inventory, _chest);
        _inventory.Add(_log, 30);
        _inventory.Add(_apple, 5);
        _inventory.Add(_axe, 1);
    }

    [TestCase]
    public void PutsAndTakesUpToWhatThereIs()
    {
        _moves.Put(_log, 100);
        AssertThat(_chest.CountOf(_log)).IsEqual(30);
        _moves.Take(_log, 12);
        AssertThat(_inventory.CountOf(_log)).IsEqual(12);
        AssertThat(_chest.CountOf(_log)).IsEqual(18);
    }

    [TestCase]
    public void WhatDoesNotFitStaysInTheBag()
    {
        _chest.Add(_apple, Chest.Capacity - 10);
        _moves.Put(_log, 30);
        AssertThat(_chest.CountOf(_log)).IsEqual(10);
        AssertThat(_inventory.CountOf(_log)).IsEqual(20);
    }

    [TestCase]
    public void PutsOnlyTheSameKinds()
    {
        _chest.Add(_log, 1);
        _moves.PutSameKinds();
        AssertThat(_chest.CountOf(_log)).IsEqual(31);
        AssertThat(_inventory.CountOf(_apple)).IsEqual(5);
    }

    [TestCase]
    public void PutsEverythingButTheTools()
    {
        _moves.PutEverything();
        AssertThat(_chest.CountOf(_log)).IsEqual(30);
        AssertThat(_chest.CountOf(_apple)).IsEqual(5);
        AssertThat(_inventory.CountOf(_axe)).IsEqual(1);
        _moves.Put(_axe, 1);
        AssertThat(_chest.CountOf(_axe)).IsEqual(1);
    }
}
