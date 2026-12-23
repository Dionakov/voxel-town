using Godot;

namespace VoxelTown;

/// <summary>
/// Random numbers taken from a hash, for choices made block by block: hashing a position always
/// gives the same number, without creating and seeding a RandomNumberGenerator for each block.
/// The bits of a hash are all random, so any few of them make a random whole number. Dividing it
/// by the size of its range brings it between 0 and 1.
/// </summary>
public static class HashRandom
{
    /// <summary>0 to 1, 1 excluded, from the lowest 16 bits.</summary>
    public static double GetFraction(long hashValue) => (hashValue & 0xFFFF) / 65536.0;

    /// <summary>
    /// 0 to 1, 1 included, from 8 bits. Each byteIndex (0 to 3) gives an independent number, so one
    /// hash is enough for several choices.
    /// </summary>
    public static double GetByteFraction(long hashValue, int byteIndex) =>
        ((hashValue >> (byteIndex * 8)) & 0xFF) / 255.0;
}
