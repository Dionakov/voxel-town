namespace VoxelTown;

/// <summary>The game's real data files, loaded once for all the tests.</summary>
public static class TestContent
{
    public static WorldContent World { get; } = WorldContent.Load();

    public static ItemCatalog Items { get; } = ItemCatalog.Load();
}
