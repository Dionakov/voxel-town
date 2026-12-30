using System.Collections.Generic;
using System.Linq;
using GdUnit4;
using Godot;
using static GdUnit4.Assertions;

namespace VoxelTown;

[TestSuite]
[RequireGodotRuntime]
public class KnockOutTest
{
    private static readonly Vector3I Bed = new(-10, 1, -10);

    [TestCase]
    public void ThePlayerWakesUpBesideTheirBedAtDawn()
    {
        TestTown town = new();
        town.Blocks.BuildHome(Bed);
        town.Town.Recruiter.PlayerBed = Bed;
        Player player = new() { Position = new Vector3(20.0f, 1.0f, 20.0f) };
        TimeOfDay clock = new() { Day = 3, DayProgress = 21.5 / 24.0 };
        Raccoons raccoons = new(town.Blocks, town.Town.Chests, () => [], new SeededRandom(1));
        KnockOut knockOut = new(player, town.Town, WalkGrid.Over(town.Blocks), raccoons, clock);
        List<string> said = [];
        knockOut.Said += said.Add;
        raccoons.Send(new Vector3I(20, 1, 15), 2);

        player.Health.Hit(50.0);
        knockOut.Tick();
        AssertThat(said).AppendFailureMessage("still standing").IsEmpty();
        player.Health.Hit(50.0);
        knockOut.Tick();
        AssertThat(player.Position.DistanceTo(Bed)).IsLess(3.0f);
        AssertThat(player.Health.Points).IsEqual(Health.Max);
        AssertThat(clock.Day).IsEqual(4);
        AssertThat(clock.GetFormattedTime()).IsEqual("06:00");
        AssertThat(raccoons.All).IsEmpty();
        AssertThat(said.Single()).StartsWith("The raccoons knocked you out");

        knockOut.Free();
        raccoons.Free();
        clock.Free();
        player.Free();
        town.Free();
    }
}
