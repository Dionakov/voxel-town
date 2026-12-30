namespace VoxelTown;

/// <summary>One reason why somebody is happy or not.</summary>
/// <param name="Points">What it adds to their happiness. Below zero if it takes some away.</param>
public sealed record HappinessCause(string Text, int Points);
