using System;

namespace VoxelTown;

/// <summary>Why the player picks the blocks of a building.</summary>
/// <param name="Goal">What happens to these blocks, such as "they go into the design".</param>
/// <param name="Action">On the button that ends it, such as "save".</param>
public sealed record PickPurpose(string Goal, string Action, Action<DesignSelection> OnPicked);
