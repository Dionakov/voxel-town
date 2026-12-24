using System;
using Godot;

namespace VoxelTown;

/// <summary>What all the towns share.</summary>
/// <param name="IsOccupied">Whether a person stands in that cell, so that no block can be placed there.</param>
/// <param name="Rails">Shared by all the towns, because rails may lead from one town to another.</param>
public sealed record Country(IBlockSpace Blocks, WalkGrid Grid, Func<Vector3I, bool> IsOccupied, Rails Rails, Purse Purse, ItemCatalog Items, Traits Traits, PeopleMaker PeopleMaker);
