namespace VoxelTown;

/// <summary>
/// Which block type a block is: its index in BlockRegistry. One byte, so an array of them is as compact as
/// a byte array. Ids may change from one version of the game to the next: saves name blocks instead.
/// </summary>
public readonly record struct BlockId(byte Value)
{
    /// <summary>Blocks the code names directly get these ids; the others follow in file name order.</summary>
    public static readonly BlockId Air = new(0);
    public static readonly BlockId Stone = new(1);
    public static readonly BlockId Dirt = new(2);
    public static readonly BlockId Grass = new(3);
    public static readonly BlockId Log = new(4);
    public static readonly BlockId Leaves = new(5);
    /// <summary>The blocks of a resource node other than its anchor.</summary>
    public static readonly BlockId NodeFiller = new(6);
    public static readonly BlockId Water = new(7);
    public static readonly BlockId Ice = new(8);
}
