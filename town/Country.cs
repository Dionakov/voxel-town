using System;
using Godot;

namespace VoxelTown;

/// <summary>What all the towns share.</summary>
/// <param name="IsOccupied">Somebody is there, so no block can be.</param>
/// <param name="Rails">They may lead from one town to another.</param>
public sealed record Country(IBlockSpace Blocks, WalkGrid Grid, Func<Vector3I, bool> IsOccupied, Rails Rails, Purse Purse, ItemCatalog Items, Traits Traits, PeopleMaker PeopleMaker);
