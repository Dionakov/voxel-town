using GdUnit4;
using Godot;
using static GdUnit4.Assertions;

namespace VoxelTown;

[TestSuite]
[RequireGodotRuntime]
public class WorldSaveTest
{
    private const string WorldName = "world_save_test";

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

        AssertThat(new WorldSave(WorldName).Write(new WorldSave.State { TerrainSeed = -7, Edits = edits })).IsTrue();
        WorldSave.State? loaded = new WorldSave(WorldName).Read();

        AssertThat(loaded).IsNotNull();
        AssertThat(loaded!.TerrainSeed).IsEqual(-7);
        AssertThat(loaded.Edits.Chunks.Keys).ContainsExactly(chunk);
        AssertThat(loaded.Edits.Chunks[chunk].Blocks.Count).IsEqual(2);
        AssertThat(loaded.Edits.Chunks[chunk].Blocks[first]).IsEqual(BlockId.Air);
        AssertThat(loaded.Edits.Chunks[chunk].Blocks[second]).IsEqual(BlockId.Log);
    }
}
