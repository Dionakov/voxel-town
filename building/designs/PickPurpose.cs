using System;

namespace VoxelTown;

/// <summary>What will be done with the blocks that the player picks.</summary>
/// <param name="Goal">What will happen to the blocks, such as "they go into the design".</param>
/// <param name="Action">What the button that ends the picking does, such as "save".</param>
public sealed record PickPurpose(string Goal, string Action, Action<DesignSelection> OnPicked);
