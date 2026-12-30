using System.Collections.Generic;
using System.Linq;
using GdUnit4;
using Godot;
using static GdUnit4.Assertions;

namespace VoxelTown;

[TestSuite]
[RequireGodotRuntime]
public class NightsTest
{
    private const double TickSeconds = 1.0 / 60.0;
    private const double Hour = 1.0 / 24.0;
    /// <summary>The land where the raccoons can appear, in blocks from the center.</summary>
    private const int LandRadius = 80;

    private readonly List<string> _said = [];
    private TestTown _town = null!;
    private TimeOfDay _clock = null!;
    private Raccoons _raccoons = null!;
    private Nights _nights = null!;

    [BeforeTest]
    public void BeforeTest()
    {
        _said.Clear();
        _town = new TestTown();
        _town.Blocks.FillNaturally(new Vector3I(-LandRadius, 0, -LandRadius), new Vector3I(LandRadius, 0, LandRadius), "grass");
        _town.Blocks.Set(new Vector3I(3, 1, 0), "trade_counter");
        _town.Give("planks", 100);
        _clock = new TimeOfDay { DayProgress = 12.0 * Hour };
        _raccoons = new Raccoons(_town.Blocks, _town.Town.Chests, () => [], new SeededRandom(1));
        _nights = new Nights(_town.Town, _raccoons, _clock, () => Vector3.Zero);
        _nights.Said += _said.Add;
        _nights._Ready();
        _nights.Tick();
    }

    [AfterTest]
    public void AfterTest()
    {
        _town.Free();
        _nights.Free();
        _raccoons.Free();
        _clock.Free();
    }

    [TestCase]
    public void RaccoonsAreAnnouncedThenComeAndSteal()
    {
        AddVillagers(4);
        AssertThat(_nights.GetForecast()).StartsWith("Tonight: 2 raccoons from the ");
        AdvanceTo(20.5);
        AssertThat(_said.Single()).StartsWith("Night is falling. 2 raccoons will come from the ");
        AssertThat(_nights.Den).IsNotNull();
        AssertThat(_raccoons.All).IsEmpty();
        AdvanceTo(21.5);
        AssertThat(_raccoons.All).HasSize(2);
        TickRaccoons(120.0);
        AssertThat(_raccoons.All).IsEmpty();
        AssertThat(_town.CountStock("planks")).IsEqual(100 - 2 * Raccoon.Armful);
        AssertThat(_said.Last()).IsEqual($"The raccoons left with {2 * Raccoon.Armful} planks");
        AssertThat(_nights.Den).IsNull();
    }

    [TestCase]
    public void RaccoonsSpreadOverTheChests()
    {
        AddVillagers(4);
        Vector3I otherChest = new(-20, 1, -20);
        _town.Blocks.Set(otherChest, Chests.BlockKey);
        _town.Town.Chests.Find(otherChest)!.Add(TestContent.Items.Get("bread"), 100);
        AdvanceTo(20.5);
        AdvanceTo(21.5);
        TickRaccoons(120.0);
        AssertThat(_town.CountStock("planks")).IsEqual(100 - Raccoon.Armful);
        AssertThat(_town.CountStock("bread")).IsEqual(100 - Raccoon.Armful);
    }

    [TestCase]
    public void NobodyComesBeforeTheFirstVillager()
    {
        AssertThat(_nights.GetForecast()).IsNull();
        AssertNobodyComes();
    }

    [TestCase]
    public void PeacefulNightsAreQuiet()
    {
        AddVillagers(4);
        _nights.ArePeaceful = true;
        AssertThat(_nights.GetForecast()).IsNull();
        AssertNobodyComes();
    }

    [TestCase]
    public void NobodyComesWhileThePlayerIsFarAway()
    {
        AddVillagers(4);
        _town.Blocks.IsEverythingLoaded = false;
        AssertNobodyComes();
    }

    private void AssertNobodyComes()
    {
        AdvanceTo(20.5);
        AdvanceTo(21.5);
        AssertThat(_raccoons.All).IsEmpty();
        AssertThat(_said).IsEmpty();
    }

    private void AddVillagers(int count)
    {
        for (int index = 0; index < count; index++)
        {
            _town.AddWorker(Jobs.None);
        }
    }

    private void AdvanceTo(double hour)
    {
        _clock.DayProgress = hour * Hour;
        _nights.Tick();
    }

    private void TickRaccoons(double seconds)
    {
        for (int tick = 0; tick < seconds / TickSeconds; tick++)
        {
            _raccoons.Tick(TickSeconds);
        }
    }
}
