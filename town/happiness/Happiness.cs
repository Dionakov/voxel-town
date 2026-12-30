using System;
using System.Collections.Generic;
using System.Linq;

namespace VoxelTown;

/// <summary>How happy somebody is, from 0 to Max, and why.</summary>
public sealed record Happiness(IReadOnlyList<HappinessCause> Causes)
{
    public const int Max = 4;
    private const double SlowestSpeed = 0.9;
    private const double SpeedPerPoint = 0.1;

    public static readonly Happiness WithoutHome = new([new HappinessCause("No home", 0)]);

    public int Points => Causes.Sum(cause => cause.Points);
    /// <summary>How fast they walk and work. 1 is the normal speed.</summary>
    public double SpeedRatio => SlowestSpeed + SpeedPerPoint * Points;

    /// <summary>Adds up the level of the home and what is around it. In a cramped home, only the level counts.</summary>
    /// <param name="home">Null for a home that isn't finished.</param>
    public static Happiness Rate(HomeReport? home, Surroundings around)
    {
        int level = home?.Level ?? 0;
        int company = around.HasCompany && level > 0 ? 1 : 0;
        int noise = around.IsNoisy && level > 0 ? -1 : 0;
        return new Happiness(
        [
            new HappinessCause(home == null ? "Unfinished home" : $"{home.Name} home", level),
            new HappinessCause(around.DescribeNeighbors(), company),
            new HappinessCause(around.DescribeNoise(), noise),
        ]);
    }

    public string DescribeSpeed()
    {
        int change = (int)Math.Round((SpeedRatio - 1.0) * 100.0);
        return change == 0 ? "walks and works at the usual speed" : $"walks and works {Math.Abs(change)}% {(change > 0 ? "faster" : "slower")}";
    }
}
