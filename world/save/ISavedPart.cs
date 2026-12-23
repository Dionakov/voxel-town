namespace VoxelTown;

/// <summary>A system with its own section in the world file.</summary>
public interface ISavedPart
{
    /// <summary>Plain data only.</summary>
    Godot.Collections.Dictionary ExportData();

    void ImportData(Godot.Collections.Dictionary data);
}
