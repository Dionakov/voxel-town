using System.Collections.Generic;
using System.Linq;
using GdUnit4;
using Godot;
using static GdUnit4.Assertions;

namespace VoxelTown;

[TestSuite]
[RequireGodotRuntime]
public class WorldSaveTest
{
    private const string WorldName = "world_save_test";

    private readonly WorldSave _save = new(WorldName);

    [AfterTest]
    public void AfterTest()
    {
        string folder = WorldSave.WorldsDir.PathJoin(WorldName);
        foreach (string file in DirAccess.GetFilesAt(folder))
        {
            DirAccess.RemoveAbsolute(folder.PathJoin(file));
        }
        DirAccess.RemoveAbsolute(folder);
    }

    [TestCase]
    public void EditsComeBackWhereTheyWere()
    {
        Vector3I chunk = new(-3, 4, 12);
        Vector3I first = new(0, 15, 7);
        Vector3I second = new(9, 1, 14);
        WorldEdits edits = WorldEdits.None.With(chunk, first, BlockId.Air).With(chunk, second, BlockId.Log);

        AssertThat(_save.Write(new WorldState(-7, edits))).IsTrue();
        WorldState loaded = _save.Read()!;

        AssertThat(loaded.TerrainSeed).IsEqual(-7);
        AssertThat(loaded.Edits.Chunks.Keys).ContainsExactly(chunk);
        AssertThat(loaded.Edits.Chunks[chunk].Blocks.Count).IsEqual(2);
        AssertThat(loaded.Edits.Chunks[chunk].Blocks[first]).IsEqual(BlockId.Air);
        AssertThat(loaded.Edits.Chunks[chunk].Blocks[second]).IsEqual(BlockId.Log);
    }

    [TestCase]
    public void EveryPartComesBack()
    {
        PlayerState player = new(new Vector3(1.5f, 70.25f, -3), IsFlyMode: true, Food: 42.5);
        CameraState camera = new(1.25, -0.5);
        TimeState time = new(12, 0.75);
        InventoryState inventory = new([new SavedStack("stone", 5), null, new SavedStack("dirt", 100)], new SavedStack("log", 1), 4);
        VillagersState villagers = new([new VillagerState(new Vector3I(1, 64, 2), new Vector3I(5, 64, 5), 5.0), new VillagerState(new Vector3I(3, 64, 4), new Vector3I(9, 64, 9), 2.0, Destination: new Vector3I(9, 64, 9))]);
        GrowthState growth = new(new Dictionary<Vector3I, double> { [new Vector3I(7, 65, -7)] = 12.5 });

        _save.Write(new WorldState(42, WorldEdits.None, player, camera, time, inventory, villagers, growth));
        WorldState loaded = _save.Read()!;

        AssertThat(loaded.Player).IsEqual(player);
        AssertThat(loaded.Camera).IsEqual(camera);
        AssertThat(loaded.Time).IsEqual(time);
        AssertThat(loaded.Inventory!.Slots).ContainsExactly(inventory.Slots);
        AssertThat(loaded.Inventory.Held).IsEqual(inventory.Held);
        AssertThat(loaded.Inventory.SelectedSlot).IsEqual(4);
        AssertThat(loaded.Villagers!.Villagers).ContainsExactly(villagers.Villagers);
        AssertThat(loaded.Growth!.SecondsLeft.Single()).IsEqual(growth.SecondsLeft.Single());
    }

    [TestCase]
    public void APartThatIsNotInTheSaveIsNull()
    {
        _save.Write(new WorldState(42, WorldEdits.None));
        AssertThat(_save.Read()!.Inventory).IsNull();
    }

    [TestCase]
    public void SavesFromBeforeSectionsStillLoad()
    {
        _save.Write(new WorldState(0, WorldEdits.None));
        ReplaceWorldFile("""
            {"seed": 4000000000, "blocks": [], "day": 3, "time_of_day": 0.5,
             "player": {"position": [1, 2, 3], "horizontal_angle": 0.25, "vertical_angle": -0.5}}
            """);
        WorldState loaded = _save.Read()!;

        AssertThat(loaded.TerrainSeed).IsEqual(-294967296);
        AssertThat(loaded.Player).IsEqual(new PlayerState(new Vector3(1, 2, 3), IsFlyMode: false));
        AssertThat(loaded.Camera).IsEqual(new CameraState(0.25, -0.5));
        AssertThat(loaded.Time).IsEqual(new TimeState(3, 0.5));
        AssertThat(loaded.Inventory).IsNull();
    }

    [TestCase]
    public void AnUnreadablePlayerPositionIsIgnored()
    {
        _save.Write(new WorldState(0, WorldEdits.None));
        ReplaceWorldFile("""{"seed": 1, "player": {"position": [1, "garbage", 3]}, "time": {"day": 2}}""");
        AssertThat(_save.Read()!.Player).IsNull();
        AssertThat(_save.Read()!.Time).IsEqual(new TimeState(2, 0));
    }

    [TestCase]
    public void ABrokenWorldFileFallsBackToTheOneBefore()
    {
        _save.Write(new WorldState(1, WorldEdits.None));
        _save.Write(new WorldState(2, WorldEdits.None));
        ReplaceWorldFile("");
        AssertThat(_save.Read()!.TerrainSeed).IsEqual(1);
    }

    private void ReplaceWorldFile(string content)
    {
        using FileAccess file = FileAccess.Open(_save.GetFolder().PathJoin(WorldSave.WorldFile), FileAccess.ModeFlags.Write);
        file.StoreString(content);
    }
}
