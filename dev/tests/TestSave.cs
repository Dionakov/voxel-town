namespace VoxelTown;

public static class TestSave
{
    /// <summary>Writes the state like a real save, and reads it again.</summary>
    public static T Reload<T>(T state) where T : class => SaveJson.Read<T>(SaveJson.Write(state));
}
