using System;
using System.Collections.Generic;
using System.Linq;
using GdUnit4;
using Godot;
using static GdUnit4.Assertions;

namespace VoxelTown;

[TestSuite]
[RequireGodotRuntime]
public class VillagersTest
{
    private const int CrowdSize = 5;
    private static readonly Vector3I FarAway = new(30, 1, 0);

    private readonly VillagerSkins _skins = VillagerSkins.Load();
    private Villagers _villagers = null!;
    private Func<Vector3I, bool> _isLoaded = null!;

    [BeforeTest]
    public void BeforeTest()
    {
        _isLoaded = _ => true;
        _villagers = CreateEmptyWorld();
        foreach (int z in Enumerable.Range(0, CrowdSize))
        {
            _villagers.Add(new Vector3I(0, 1, z));
        }
    }

    [AfterTest]
    public void AfterTest()
    {
        _villagers.Free();
    }

    [TestCase]
    public void AnOrderReachesTheWholeCrowd()
    {
        _villagers.SendAllTo(FarAway);
        TickFor(seconds: 5.0);
        AssertThat(_villagers.GetChildren().OfType<Villager>().All(villager => villager.Cell.X > 10)).IsTrue();
    }

    [TestCase]
    public void VillagersWaitWhileTheirChunkIsNotLoaded()
    {
        _isLoaded = _ => false;
        _villagers.SendAllTo(FarAway);
        TickFor(seconds: 1.0);
        AssertThat(_villagers.GetChildren().OfType<Villager>().All(villager => villager.Cell.X == 0)).IsTrue();
    }

    [TestCase]
    public void TheNearestVillagerOnALineIsFound()
    {
        Vector3 eyes = new(0.5f, 2.0f, -3.0f);
        AssertThat(_villagers.FindOnLine(eyes, eyes + 20.0f * Vector3.Back)).IsSame(_villagers.All[0]);
        AssertThat(_villagers.FindOnLine(eyes, eyes + Vector3.Back)).IsNull();
        AssertThat(_villagers.FindOnLine(eyes, eyes + 20.0f * Vector3.Forward)).IsNull();
    }

    [TestCase]
    public void TheOneInTheMiddleOfTheViewIsWatched()
    {
        Vector3 eyes = new(-4.0f, 1.9f, 2.5f);
        AssertThat(_villagers.FindWatched(eyes, Vector3.Right)).IsSame(_villagers.All[2]);
        AssertThat(_villagers.FindWatched(eyes, Vector3.Left)).IsNull();
        AssertThat(_villagers.FindWatched(eyes + 20.0f * Vector3.Left, Vector3.Right)).IsNull();
    }

    [TestCase]
    public void SavedVillagersGoOnWithTheirOrder()
    {
        _villagers.SendAllTo(FarAway);
        TickFor(seconds: 2.0);
        Villagers loaded = SaveAndLoad(_villagers.GetState().Export());
        AssertThat(Json.Stringify(loaded.GetState().Export())).IsEqual(Json.Stringify(_villagers.GetState().Export()));
        AssertThat(ListStates(loaded).All(state => state.Destination == FarAway && state.Cell.X > 0)).IsTrue();
        AssertThat(ListStates(loaded).All(state => state.WalkedDistanceTotal > 1.0)).IsTrue();
        loaded.Free();
    }

    [TestCase]
    public void VillagersFromBeforeDistancesWereSavedStartAtZero()
    {
        _villagers.SendAllTo(FarAway);
        TickFor(seconds: 2.0);
        Godot.Collections.Dictionary data = _villagers.GetState().Export();
        foreach (Variant villager in data["list"].AsGodotArray())
        {
            villager.AsGodotDictionary().Remove("walked_distance_total");
        }
        Villagers loaded = SaveAndLoad(data);
        AssertThat(loaded.Count).IsEqual(CrowdSize);
        AssertThat(ListStates(loaded).All(state => state.WalkedDistanceTotal == 0.0)).IsTrue();
        loaded.Free();
    }

    [TestCase]
    public void SavedVillagersKeepTheirSkin()
    {
        string skinOfAnother = _skins.Pick(3).Name;
        AssertThat(LoadFirstVillager(savedSkin: skinOfAnother).Person!.SkinName).IsEqual(skinOfAnother);
    }

    [TestCase]
    public void SavesWithoutAKnownSkinStillLoad()
    {
        string firstSkin = _skins.Pick(0).Name;
        AssertThat(LoadFirstVillager(savedSkin: default).Person!.SkinName).AppendFailureMessage("no skin").IsEqual(firstSkin);
        AssertThat(LoadFirstVillager(savedSkin: "unknown").Person!.SkinName).AppendFailureMessage("unknown skin").IsEqual(firstSkin);
        AssertThat(LoadFirstVillager(savedSkin: 42).Person!.SkinName).AppendFailureMessage("not a name").IsEqual(firstSkin);
    }

    [TestCase]
    public void UnreadableVillagersAreSkipped()
    {
        Godot.Collections.Dictionary data = _villagers.GetState().Export();
        data["list"].AsGodotArray().Add("garbage");
        data["list"].AsGodotArray().Add(new Godot.Collections.Dictionary { ["cell"] = "garbage" });
        Villagers loaded = SaveAndLoad(data);
        AssertThat(loaded.Count).IsEqual(CrowdSize);
        loaded.Free();
    }

    [TestCase]
    public void AnOrderWaitsUntilItsDestinationIsLoaded()
    {
        _isLoaded = cell => cell.X < 16;
        _villagers.SendAllTo(FarAway);
        TickFor(seconds: 1.0);
        AssertThat(ListStates(_villagers).All(state => state.Destination == FarAway && state.Cell.X == 0)).IsTrue();
        _isLoaded = _ => true;
        TickFor(seconds: 5.0);
        AssertThat(ListStates(_villagers).All(state => state.Cell.X > 10)).IsTrue();
    }

    private Villagers CreateEmptyWorld()
    {
        Villagers villagers = new() { VillagerScene = GD.Load<PackedScene>("res://villagers/villager.tscn") };
        villagers.Setup(new WalkGrid(cell => cell.Y == 0, _ => false, _ => 1.0), cell => _isLoaded(cell), _skins, Traits.Load(), TestContent.Items);
        return villagers;
    }

    /// <param name="savedSkin">Replaces the skin in the saved data. Nil removes it, as in older saves.</param>
    private VillagerState LoadFirstVillager(Variant savedSkin)
    {
        Godot.Collections.Dictionary data = _villagers.GetState().Export();
        Godot.Collections.Dictionary firstVillager = data["list"].AsGodotArray()[0].AsGodotDictionary();
        firstVillager.Remove("person");
        if (savedSkin.VariantType != Variant.Type.Nil)
        {
            firstVillager["skin"] = savedSkin;
        }
        Villagers loaded = SaveAndLoad(data);
        VillagerState state = ListStates(loaded)[0];
        loaded.Free();
        return state;
    }

    /// <summary>Converts the data to JSON and back, like a real save, then loads villagers from it.</summary>
    private Villagers SaveAndLoad(Godot.Collections.Dictionary data)
    {
        Villagers loaded = CreateEmptyWorld();
        loaded.Restore(VillagersState.Import(Json.ParseString(Json.Stringify(data)).AsGodotDictionary()));
        return loaded;
    }

    private static List<VillagerState> ListStates(Villagers villagers) =>
        villagers.GetChildren().OfType<Villager>().Select(villager => villager.GetState()).ToList();

    private void TickFor(double seconds)
    {
        const double tick = 1.0 / 60.0;
        for (int index = 0; index < seconds / tick; index++)
        {
            _villagers.Tick(tick);
        }
    }
}
