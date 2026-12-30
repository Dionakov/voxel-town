namespace VoxelTown;

/// <summary>
/// The head and the clothes of a villager. Saves keep the names, which are those of the files, so don't rename the
/// files.
/// </summary>
public sealed record Outfit(string Head, string Top, string Trousers);
