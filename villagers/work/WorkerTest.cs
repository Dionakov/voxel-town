using System;
using System.Collections.Generic;
using GdUnit4;
using Godot;
using static GdUnit4.Assertions;

namespace VoxelTown;

[TestSuite]
[RequireGodotRuntime]
public class WorkerTest
{
    private const string SmallEater = "small_eater";
    private static readonly WalkGrid FlatGround = new(cell => cell.Y == 0, _ => false, _ => 1.0);
    private static readonly Vector3I Start = new(0, 1, 0);

    [TestCase]
    public void SmallEatersGetHungryHalfAsFastAsOrdinaryWorkers()
    {
        Traits traits = Traits.Load();
        double ordinaryHungerSpeed = MeasureHungerSpeed(traits.Ordinary);
        double smallEaterHungerSpeed = MeasureHungerSpeed(traits.Find(SmallEater) ?? throw new InvalidOperationException());
        AssertThat(smallEaterHungerSpeed).IsEqualApprox(ordinaryHungerSpeed / 2, 0.01).IsNotZero();
    }

    private static double MeasureHungerSpeed(Trait trait)
    {
        Pathfinder pathfinder = new(FlatGround);
        Worker worker = new(new Walker(FlatGround, pathfinder, new WalkerSpeeds(), Start, 0.0),
            trait, new Skills(new Dictionary<string, int>()), new Claims());
        double initialFood = worker.Needs.Food;
        worker.Tick(60);
        return initialFood - worker.Needs.Food;
    }
}
