using Godot;

namespace VoxelTown;

/// <summary>The player's money.</summary>
public class Purse
{
    /// <summary>The id for money in a ProductionLog, which counts earned Toxels like items that were made.</summary>
    public static readonly StringName CurrencyId = "toxels";

    public int Toxels { get; private set; }

    public void Restore(int toxels) => Toxels = toxels;

    public void Earn(int toxels) => Toxels += toxels;

    public bool CanPay(int toxels) => Toxels >= toxels;

    /// <summary>Check CanPay() first.</summary>
    public void Pay(int toxels) => Toxels -= toxels;
}
