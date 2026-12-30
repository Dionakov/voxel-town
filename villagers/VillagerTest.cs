using System.Collections.Generic;
using GdUnit4;
using Godot;
using static GdUnit4.Assertions;

namespace VoxelTown;

[TestSuite]
[RequireGodotRuntime]
public class VillagerTest
{
    private static readonly WalkGrid FlatGround = new(cell => cell.Y == 0, _ => false, _ => 1.0);
    private static readonly Outfit Clothes = new("red_hoodie", "red_hoodie", "red_hoodie");
    private static readonly Vector3I Start = new(0, 1, 0);

    private Villager _villager = null!;

    [BeforeTest]
    public void BeforeTest()
    {
        Pathfinder pathfinder = new(FlatGround);
        _villager = GD.Load<PackedScene>("res://villagers/villager.tscn").Instantiate<Villager>();
        _villager.Setup(
            new Worker(new Walker(FlatGround, pathfinder, new WalkerSpeeds(), Start, 0.0), Traits.Load().Ordinary, new Skills(new Dictionary<string, int>()), new Claims()),
            new Stroll(FlatGround, pathfinder, new SeededRandom(1), Start),
            new Person("Ada", "ordinary", Clothes),
            new Wardrobe().GetParts(Clothes),
            bed: null);
    }

    [AfterTest]
    public void AfterTest()
    {
        _villager.Free();
    }

    [TestCase]
    public void AVillagerWithoutWorkMovesAround()
    {
        for (int tick = 0; tick < 1200 && _villager.Cell == Start; tick++)
        {
            if (_villager.NeedsPath)
            {
                _villager.FindPath();
            }
            _villager.Tick(1.0 / 60.0);
        }
        AssertThat(_villager.Cell).IsNotEqual(Start);
    }

    [TestCase]
    public void AVillagerTakesUpTwoBlocks()
    {
        AssertThat(_villager.OverlapsBlock(Start)).IsTrue();
        AssertThat(_villager.OverlapsBlock(Start + Vector3I.Up)).IsTrue();
        AssertThat(_villager.OverlapsBlock(Start + 2 * Vector3I.Up)).IsFalse();
        AssertThat(_villager.OverlapsBlock(Start + Vector3I.Right)).IsFalse();
        AssertThat(_villager.OverlapsBlock(Start + Vector3I.Down)).AppendFailureMessage("the ground").IsFalse();
    }
}
