using System;
using System.Collections.Generic;
using System.Linq;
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

    [TestCase]
    public void TheSpeedFactorsMultiplyToTheWorkSpeed()
    {
        Trait quickHands = Traits.Load().Find("quick_hands") ?? throw new InvalidOperationException();
        Worker worker = CreateWorker(quickHands, new Skills(new Dictionary<string, int> { ["Farmer"] = 3 }));
        worker.Needs.Restore(food: 7.5, rest: 100.0);

        IReadOnlyList<SpeedFactor> factors = worker.ListSpeedFactors("Farmer");
        AssertThat(factors.Select(factor => factor.Name)).ContainsExactly("Quick hands", "3 stars", "Hungry");
        AssertThat(factors.Aggregate(1.0, (speed, factor) => speed * factor.Ratio)).IsEqualApprox(worker.MeasureWorkSpeed("Farmer"), 0.001);
    }

    private static double MeasureHungerSpeed(Trait trait)
    {
        Worker worker = CreateWorker(trait, new Skills(new Dictionary<string, int>()));
        double initialFood = worker.Needs.Food;
        worker.Tick(60);
        return initialFood - worker.Needs.Food;
    }

    private static Worker CreateWorker(Trait trait, Skills skills) =>
        new(new Walker(FlatGround, new Pathfinder(FlatGround), new WalkerSpeeds(), Start, 0.0), trait, skills, new Claims());
}
