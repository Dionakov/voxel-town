using System;
using System.Numerics;

namespace VoxelTown;

/// <summary>
/// Random numbers that are always the same for a seed: the same ones as Godot's RandomNumberGenerator, so
/// existing worlds don't change. Plain C#, because the terrain creates one for every tree and landmark, and
/// a Godot object is slow to create.
/// The algorithm is PCG32 (pcg-random.org).
/// </summary>
public class SeededRandom
{
    private const ulong Multiplier = 6364136223846793005;
    /// <summary>Godot's default stream number, turned into an odd increment.</summary>
    private const ulong Increment = (1442695040888963407 << 1) | 1;

    private ulong _state;

    public SeededRandom(ulong seed)
    {
        NextUInt();
        _state += seed;
        NextUInt();
    }

    public uint NextUInt()
    {
        ulong previous = _state;
        _state = previous * Multiplier + Increment;
        uint mixed = (uint)(((previous >> 18) ^ previous) >> 27);
        return BitOperations.RotateRight(mixed, (int)(previous >> 59));
    }

    /// <summary>A random number from 0 to 1.</summary>
    public float NextFraction()
    {
        uint exponentBits = NextUInt();
        if (exponentBits == 0)
            return 0.0f;
        uint digits = NextUInt() | 0x80000001;
        return MathF.ScaleB(digits, -32 - BitOperations.LeadingZeroCount(exponentBits));
    }

    public float NextFloat(float min, float max) => NextFraction() * (max - min) + min;

    /// <summary>A random whole number from min to max, both included.</summary>
    public int NextInt(int min, int max)
    {
        if (min == max)
            return min;
        uint valueCount = (uint)(max - min) + 1;
        // Skip the lowest values, so that every result has the same chance.
        uint lowestAccepted = (0 - valueCount) % valueCount;
        uint roll = NextUInt();
        while (roll < lowestAccepted)
        {
            roll = NextUInt();
        }
        return min + (int)(roll % valueCount);
    }
}
