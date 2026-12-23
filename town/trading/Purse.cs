namespace VoxelTown;

/// <summary>The player's money.</summary>
public class Purse
{
    public int Toxels { get; private set; }

    public void Restore(int toxels) => Toxels = toxels;

    public void Earn(int toxels) => Toxels += toxels;

    public bool CanPay(int toxels) => Toxels >= toxels;

    /// <summary>Check CanPay() first.</summary>
    public void Pay(int toxels) => Toxels -= toxels;
}
