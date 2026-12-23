using System.Collections.Generic;
using Godot;

namespace VoxelTown;

/// <summary>What the landmarks put in one chunk column. Blocks: block id by world position.</summary>
public record LandmarkPieces(IReadOnlyDictionary<Vector3I, BlockId> Blocks, IReadOnlyList<NodePlan> Nodes);
