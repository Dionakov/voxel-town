using System.Collections.Generic;
using Godot;

namespace VoxelTown;

/// <summary>The blocks of one landmark, by world position. BlockId.Air clears what was there.</summary>
public class LandmarkPlan
{
    public Landmark Landmark { get; }
    /// <summary>The first air block above the ground, at the center.</summary>
    public Vector3I Origin { get; }
    public Vector2I Column => new(Origin.X, Origin.Z);
    public IReadOnlyDictionary<Vector3I, BlockId> Blocks => _blocks;
    /// <summary>The lowest corner of each rich ore node. The nodes replace the blocks of the plan.</summary>
    public IReadOnlyList<Vector3I> NodeAnchors => _nodeAnchors;

    /// <summary>The position of the old chest. Null if the landmark has none, or if the plan isn't drawn yet.</summary>
    public Vector3I? OldChest { get; private set; }

    private readonly Dictionary<Vector3I, BlockId> _blocks = [];
    private readonly List<Vector3I> _nodeAnchors = [];

    public LandmarkPlan(Landmark plannedLandmark, Vector3I center)
    {
        Landmark = plannedLandmark;
        Origin = center;
    }

    public void Put(Vector3I offset, BlockId blockId)
    {
        PutAt(Origin + offset, blockId);
    }

    public void PutAt(Vector3I position, BlockId blockId)
    {
        _blocks[position] = blockId;
    }

    public void PutOldChest(Vector3I position)
    {
        PutAt(position, BlockRegistry.GetByKey(OldChests.BlockKey).Id);
        OldChest = position;
    }

    public void AddNode(Vector3I anchor)
    {
        _nodeAnchors.Add(anchor);
    }

    public void PutBox(Vector3I first, Vector3I last, BlockId blockId)
    {
        for (int y = first.Y; y < last.Y + 1; y++)
        {
            for (int z = first.Z; z < last.Z + 1; z++)
            {
                for (int x = first.X; x < last.X + 1; x++)
                {
                    Put(new Vector3I(x, y, z), blockId);
                }
            }
        }
    }

    /// <summary>Fills the space from the offset down to the ground, so that nothing floats above a slope.</summary>
    public void PutSupport(Vector3I offset, BlockId blockId, TerrainShape shape)
    {
        int ground = shape.GetSurfaceHeight(Origin.X + offset.X, Origin.Z + offset.Z);
        for (int y = ground; y < Origin.Y + offset.Y; y++)
        {
            PutAt(new Vector3I(Origin.X + offset.X, y, Origin.Z + offset.Z), blockId);
        }
    }

    public bool IsNear(Vector2I column) =>
        ((Vector2)(column - Column)).Length() <= Landmark.Reach;
}
