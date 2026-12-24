using Godot;

namespace VoxelTown;

/// <summary>The player's money.</summary>
public class Purse
{
    /// <summary>In a ProductionLog, where money counts as one more thing that people make.</summary>
    public static readonly StringName CurrencyId = "toxels";

    public int Toxels { get; private set; }

    public void Restore(int toxels) => Toxels = toxels;

    public void Earn(int toxels) => Toxels += toxels;

    public bool CanPay(int toxels) => Toxels >= toxels;

    /// <summary>Check CanPay() first.</summary>
    public void Pay(int toxels) => Toxels -= toxels;
}
