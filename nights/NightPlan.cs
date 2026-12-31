using System;
using Godot;

namespace VoxelTown;

/// <summary>What comes in one night.</summary>
/// <param name="Side">The side of the town that they come from: a horizontal vector with a length of 1.</param>
public readonly record struct NightPlan(int RaccoonCount, Vector3I Side)
{
    /// <summary>Few enough that a town never needs an army.</summary>
    private const int MaxRaccoons = 10;
    private const int VillagersPerRaccoon = 2;

    /// <summary>North is the top of the map.</summary>
    private static readonly (string Name, Vector3I Direction)[] Sides =
    [
        ("north", Vector3I.Forward),
        ("east", Vector3I.Right),
        ("south", Vector3I.Back),
        ("west", Vector3I.Left),
    ];

    public string SideName => Array.Find(Sides, IsSide).Name;

    /// <summary>
    /// Plans a night. The number of raccoons only depends on the number of villagers, so that a town that
    /// takes its time isn't punished. The side is always the same for a night of a town.
    /// </summary>
    public static NightPlan Make(int day, Vector3I townCenter, int villagerCount)
    {
        SeededRandom random = new((ulong)GD.Hash(new Vector3I(townCenter.X, day, townCenter.Z)));
        int raccoonCount = villagerCount == 0 ? 0 : Math.Clamp(villagerCount / VillagersPerRaccoon, 1, MaxRaccoons);
        return new NightPlan(raccoonCount, Sides[random.NextInt(0, Sides.Length - 1)].Direction);
    }

    private bool IsSide((string Name, Vector3I Direction) side) => side.Direction == Side;
}
