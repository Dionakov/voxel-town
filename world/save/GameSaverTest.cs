using System.Collections.Generic;
using System.Linq;
using GdUnit4;
using Godot;
using static GdUnit4.Assertions;

namespace VoxelTown;

/// <summary>
/// Saves a game in which every system has something to remember, and loads it into a new game. The tests find the
/// saved parts by themselves, so they fail when a new part of WorldState or TownState isn't connected everywhere.
/// </summary>
[TestSuite]
[RequireGodotRuntime]
public class GameSaverTest
{
    private static readonly WorldSave PlayedSave = new("game_saver_test_played");
    private static readonly WorldSave OtherSave = new("game_saver_test_other");

    private readonly List<SavedGame> _games = [];

    [AfterTest]
    public void AfterTest()
    {
        foreach (SavedGame game in _games)
        {
            game.Free();
        }
        _games.Clear();
        foreach (string folder in new[] { PlayedSave.GetFolder(), OtherSave.GetFolder() })
        {
            foreach (string file in DirAccess.GetFilesAt(folder))
            {
                DirAccess.RemoveAbsolute(folder.PathJoin(file));
            }
            DirAccess.RemoveAbsolute(folder);
        }
    }

    /// <summary>
    /// Without this, the next test would prove nothing: a part that is the same in a new game seems to come back
    /// even if nobody loads it. If it fails for a new part, change that part in SavedGame.Play().
    /// </summary>
    [TestCase]
    public void EveryPartIsInTheSaveOfAPlayedGame()
    {
        Dictionary<string, string> played = DescribeParts(PlayAndSave());
        Dictionary<string, string> untouched = DescribeParts(SaveAndRead(StartGame(OtherSave), OtherSave));
        string[] same = played.Keys.Where(part => played[part] == untouched[part]).ToArray();
        AssertThat(same.Length).OverrideFailureMessage($"Not in the save, or not changed by SavedGame.Play(): {string.Join(", ", same)}").IsEqual(0);
    }

    [TestCase]
    public void EveryPartComesBackAfterLoading()
    {
        WorldState state = PlayAndSave();
        SavedGame game = StartGame(OtherSave);
        game.Load(state);
        Dictionary<string, string> played = DescribeParts(state);
        Dictionary<string, string> loaded = DescribeParts(SaveAndRead(game, OtherSave));
        string[] lost = played.Keys.Where(part => played[part] != loaded[part]).ToArray();
        AssertThat(lost.Length).OverrideFailureMessage($"Different after loading: {string.Join(", ", lost)}").IsEqual(0);
    }

    private WorldState PlayAndSave()
    {
        SavedGame game = StartGame(PlayedSave);
        game.Play();
        return SaveAndRead(game, PlayedSave);
    }

    private SavedGame StartGame(WorldSave save)
    {
        SavedGame game = new(save);
        _games.Add(game);
        return game;
    }

    private static WorldState SaveAndRead(SavedGame game, WorldSave save)
    {
        AssertThat(game.Saver.Save()).IsTrue();
        return save.Read()!;
    }

    /// <summary>Each part of the save as text, by name. The text is empty if the save doesn't have the part.</summary>
    private static Dictionary<string, string> DescribeParts(WorldState state) =>
        DescribeProperties(state).Concat(DescribeProperties(state.Town ?? new TownState())).ToDictionary();

    /// <summary>The properties that a save writes as a section: those whose type has Export().</summary>
    private static IEnumerable<KeyValuePair<string, string>> DescribeProperties<T>(T state) =>
        from property in typeof(T).GetProperties()
        let export = property.PropertyType.GetMethod("Export")
        where export != null
        select KeyValuePair.Create($"{typeof(T).Name}.{property.Name}", property.GetValue(state) is object part ? Json.Stringify((Godot.Collections.Dictionary)export.Invoke(part, null)!) : "");
}
