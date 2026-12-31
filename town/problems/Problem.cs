namespace VoxelTown;

/// <summary>Something that goes wrong in the town, and what it is about. Only the parts that fit the kind are set.</summary>
/// <param name="Task">The goods that are missing.</param>
/// <param name="Job">The job that nobody has.</param>
/// <param name="Villager">Somebody who has the problem.</param>
public sealed record Problem(ProblemKind Kind, string Title, string Detail, WorkTask? Task = null, string? Job = null, Villager? Villager = null);
