using System.Linq;
using GdUnit4;
using Godot;
using static GdUnit4.Assertions;

namespace VoxelTown;

[TestSuite]
[RequireGodotRuntime]
public class ShipmentsTest
{
    private static readonly ItemDefinition Bread = TestContent.Items.Get("bread");
    private static readonly Vector3I Flag = new(300, 1, 0);
    private static readonly Vector3I FarChest = Flag + new Vector3I(5, 0, 0);
    private static readonly Vector3I FarCounter = Flag + new Vector3I(5, 0, 10);

    private TestTown _town = null!;
    private Town _newTown = null!;

    private Shipments Shipments => _town.Towns.Shipments;

    /// <summary>Two towns, each with a chest and a Trade Spot.</summary>
    [BeforeTest]
    public void BeforeTest()
    {
        _town = new TestTown();
        _town.Blocks.Set(FarChest, Chests.BlockKey);
        BuildTradeSpot(new Vector3I(10, 1, 10));
        BuildTradeSpot(FarCounter);
        _newTown = _town.Towns.Add(Flag);
    }

    [AfterTest]
    public void AfterTest() => _town.Free();

    [TestCase]
    public void WhatATownOrdersArrivesAfterTheTrip()
    {
        GiveSpare(100);
        _newTown.Orders.Set(Bread, 30);
        Shipments.Tick(1.0);
        AssertThat(Shipments.CountUnderway(_newTown, Bread)).IsEqual(30);
        AssertThat(_newTown.Chests.CountOf(Bread)).IsEqual(0);
        Shipments.Tick(300.0 / Shipments.Speed);
        AssertThat(_newTown.Chests.CountOf(Bread)).IsEqual(30);
        AssertThat(Shipments.DeliveredCount).IsEqual(30);
        AssertThat(Shipments.All).IsEmpty();
    }

    [TestCase]
    public void ATownKeepsWhatItNeeds()
    {
        GiveSpare(5);
        int before = _town.CountStock("bread");
        _newTown.Orders.Set(Bread, 100);
        Shipments.Tick(1.0);
        AssertThat(_town.CountStock("bread")).IsEqual(before - 5);
        Shipments.Tick(300.0);
        Shipments.Tick(5.0);
        AssertThat(Shipments.All).IsEmpty();
    }

    [TestCase]
    public void TwoOrdersForTheSameGoodsDoNotGoBackAndForth()
    {
        GiveSpare(100);
        _town.Town.Orders.Set(Bread, _town.CountStock("bread"));
        _newTown.Orders.Set(Bread, 30);
        Shipments.Tick(1.0);
        AssertThat(Shipments.All).IsEmpty();
    }

    [TestCase]
    public void NothingLeavesWithoutATradeSpotOnBothSides()
    {
        GiveSpare(100);
        _newTown.Orders.Set(Bread, 30);
        _town.Blocks.RemoveBlock(FarCounter);
        Shipments.Tick(1.0);
        AssertThat(Shipments.All).IsEmpty();
    }

    [TestCase]
    public void GoodsWaitForRoom()
    {
        GiveSpare(100);
        Chest chest = _newTown.Chests.Find(FarChest)!;
        chest.Add(TestContent.Items.Get("log"), Chest.Capacity - 10);
        _newTown.Orders.Set(Bread, 30);
        Shipments.Tick(1.0);
        Shipments.Tick(300.0);
        AssertThat(chest.CountOf(Bread)).IsEqual(10);
        AssertThat(Shipments.All.Single().Count).IsEqual(20);
    }

    [TestCase]
    public void OrdersAndShipmentsComeBackFromASave()
    {
        GiveSpare(100);
        _newTown.Orders.Set(Bread, 30);
        Shipments.Tick(1.0);
        NewTownsState saved = NewTownsState.Import(Json.ParseString(Json.Stringify(_town.Towns.GetNewTownsState().Export())).AsGodotDictionary());

        TestTown loaded = new();
        loaded.Towns.Restore(saved);
        Town town = loaded.Towns.All[1];
        AssertThat(town.Orders.Get(Bread)).IsEqual(30);
        AssertThat(loaded.Towns.Shipments.CountUnderway(town, Bread)).IsEqual(30);
        loaded.Free();
    }

    /// <summary>On top of what the first town keeps.</summary>
    private void GiveSpare(int count)
    {
        _town.Give("bread", _town.Town.Goals.GetGoal(Bread));
        int spare = Shipments.CountSpare(_town.Town, Bread);
        _town.Town.Chests.Take(Bread, spare);
        _town.Give("bread", count);
    }

    private void BuildTradeSpot(Vector3I counter)
    {
        _town.Blocks.BuildHome(counter);
        _town.Blocks.Set(counter, "trade_counter");
    }
}
