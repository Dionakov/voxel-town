using System;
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

        AssertThat(_save.Write(MakeState(-7) with { Edits = edits })).IsTrue();
        WorldState loaded = _save.Read()!;

        AssertThat(loaded.TerrainSeed).IsEqual(-7);
        AssertThat(loaded.Edits.Chunks.Keys).ContainsExactly(chunk);
        AssertThat(loaded.Edits.Chunks[chunk].Blocks.Count).IsEqual(2);
        AssertThat(loaded.Edits.Chunks[chunk].Blocks[first]).IsEqual(BlockId.Air);
        AssertThat(loaded.Edits.Chunks[chunk].Blocks[second]).IsEqual(BlockId.Log);
    }

    [TestCase]
    public void ASavedWorldIsInTheList()
    {
        AssertThat(SavedWorlds.List().Any(world => world.Name == WorldName)).IsFalse();
        _save.Write(MakeState(1));
        SavedWorlds.SavedWorld saved = SavedWorlds.List().Single(world => world.Name == WorldName);
        AssertThat((DateTime.Now - saved.LastPlayed).Duration().TotalMinutes).IsLess(1.0);
    }

    [TestCase]
    public void TheDirectionOfABlockComesBack()
    {
        BlockId turned = BlockRegistry.GetTurned(BlockRegistry.GetByKey("wooden_steps"), 3).Id;
        _save.Write(MakeState(1) with { Edits = WorldEdits.None.With(Vector3I.Zero, Vector3I.One, turned) });
        AssertThat(_save.Read()!.Edits.Chunks[Vector3I.Zero].Blocks[Vector3I.One]).IsEqual(turned);
    }

    [TestCase]
    public void EveryPartComesBack()
    {
        PlayerState player = new(new Vector3(1.5f, 70.25f, -3), IsFlyMode: true, Food: 42.5);
        CameraState camera = new(1.25, -0.5);
        TimeState time = new(12, 0.75);
        InventoryState inventory = new([new SavedStack("stone", 5), null, new SavedStack("dirt", 100)], new SavedStack("log", 1), 4);
        VillagersState villagers = new(
        [
            new VillagerState(new Vector3I(1, 64, 2), new Vector3I(5, 64, 5), 5.0),
            new VillagerState(new Vector3I(3, 64, 4), new Vector3I(9, 64, 9), 2.0, Destination: new Vector3I(9, 64, 9)),
        ]);
        GrowthState growth = new(new Dictionary<Vector3I, double> { [new Vector3I(7, 65, -7)] = 12.5 });

        _save.Write(MakeState(42) with { Player = player, Camera = camera, Time = time, Inventory = inventory, Villagers = villagers, Growth = growth });
        WorldState loaded = _save.Read()!;

        AssertThat(loaded.Player).IsEqual(player);
        AssertThat(loaded.Camera).IsEqual(camera);
        AssertThat(loaded.Time).IsEqual(time);
        AssertThat(loaded.Inventory.Slots).ContainsExactly(inventory.Slots);
        AssertThat(loaded.Inventory.Held).IsEqual(inventory.Held);
        AssertThat(loaded.Inventory.SelectedSlot).IsEqual(4);
        AssertThat(loaded.Villagers.Villagers).ContainsExactly(villagers.Villagers);
        AssertThat(loaded.Growth.SecondsLeft.Single()).IsEqual(growth.SecondsLeft.Single());
    }

    [TestCase]
    public void ASaveWithAnotherFormatIsNotLoaded()
    {
        _save.Write(MakeState(1));
        _save.Write(MakeState(2));
        ReplaceWorldFile("""{"blocks": [], "world": {"terrain_seed": 3}}""");
        AssertThat(_save.Read()).IsNull();
    }

    [TestCase]
    public void ABrokenWorldFileFallsBackToTheOneBefore()
    {
        _save.Write(MakeState(1));
        _save.Write(MakeState(2));
        ReplaceWorldFile("");
        AssertThat(_save.Read()!.TerrainSeed).IsEqual(1);
    }

    /// <summary>The state of a new game.</summary>
    private WorldState MakeState(int seed)
    {
        SavedGame game = new(_save);
        game.Saver.Save();
        game.Free();
        return _save.Read()! with { TerrainSeed = seed };
    }

    private void ReplaceWorldFile(string content)
    {
        using FileAccess file = FileAccess.Open(_save.GetFolder().PathJoin(WorldSave.WorldFile), FileAccess.ModeFlags.Write);
        file.StoreString(content);
    }
}
