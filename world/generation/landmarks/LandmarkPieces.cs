using System.Collections.Generic;
using Godot;

namespace VoxelTown;

/// <summary>The parts of all the landmarks that are in one chunk column. Blocks contains block ids by world position.</summary>
public record LandmarkPieces(IReadOnlyDictionary<Vector3I, BlockId> Blocks, IReadOnlyList<NodePlan> Nodes);
