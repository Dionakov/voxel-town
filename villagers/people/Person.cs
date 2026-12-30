using System.Collections.Generic;

namespace VoxelTown;

/// <summary>The identity of a villager, which never changes.</summary>
/// <param name="Stars">How many stars they had in each job when they arrived. Null for none.</param>
public sealed record Person(string Name, string TraitId, string SkinName, IReadOnlyDictionary<string, int>? Stars = null);
