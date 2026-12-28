using System.Collections.Generic;
using System.Linq;
using GdUnit4;
using Godot;
using static GdUnit4.Assertions;

namespace VoxelTown;

[TestSuite]
[RequireGodotRuntime]
public class MiningReachTest
{
    private static readonly Vector3I Iron = new(0, 1, 100);

    private TestTown _town = null!;

    [BeforeTest]
    public void BeforeTest()
    {
        _town = new TestTown();
        _town.Blocks.Set(Iron, "node_iron_normal");
    }

    [AfterTest]
    public void AfterTest() => _town.Free();

    [TestCase]
    public void MinersWorkWithin48BlocksOfAnyChest()
    {
        AssertThat(MiningReach.Covers([TestTown.ChestCell], Iron)).IsFalse();
        AssertThat(MiningReach.Covers([TestTown.ChestCell, Iron + new Vector3I(48, 0, 0)], Iron)).IsTrue();
        AssertThat(MiningReach.Covers([Iron + new Vector3I(49, 0, 0)], Iron)).IsFalse();
    }

    [TestCase]
    public void TheGameSaysWhatAChestMakesPossibleButNotTwice()
    {
        List<string> said = [];
        new MiningNews(_town.Blocks, _town.Towns).Said += said.Add;
        _town.Blocks.Set(new Vector3I(5, 1, 5), Chests.BlockKey);
        AssertThat(said).IsEmpty();
        _town.Blocks.Set(Iron + new Vector3I(3, 0, 0), Chests.BlockKey);
        AssertThat(said.Single()).IsEqual("Miners can now work here: iron");
        _town.Blocks.Set(Iron + new Vector3I(5, 0, 0), Chests.BlockKey);
        AssertThat(said.Count).IsEqual(1);
    }
}
