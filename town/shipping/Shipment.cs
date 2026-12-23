namespace VoxelTown;

/// <summary>Goods on their way from one town to another.</summary>
public class Shipment(Town to, ItemDefinition item, int count, double seconds)
{
    public Town To => to;
    public ItemDefinition Item => item;
    public int Count { get; private set; } = count;
    /// <summary>Before it arrives. 0 while it waits for room in the chests.</summary>
    public double SecondsLeft { get; private set; } = seconds;

    /// <summary>Returns how many goods went into the chests.</summary>
    public int Tick(double delta)
    {
        SecondsLeft -= delta;
        if (SecondsLeft > 0.0)
            return 0;
        SecondsLeft = 0.0;
        int unloaded = to.Chests.Add(item, Count);
        Count -= unloaded;
        return unloaded;
    }
}
