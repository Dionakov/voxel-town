using System.Collections.Generic;
using Godot;

namespace VoxelTown;

/// <summary>The blocks of one landmark, by world position. BlockId.Air clears what was there.</summary>
public class LandmarkPlan
{
    public Landmark Landmark { get; set; }
    /// <summary>The first air block above the ground, at the center.</summary>
    public Vector3I Origin { get; set; }
    public Vector2I Column => new(Origin.X, Origin.Z);
    public Dictionary<Vector3I, BlockId> Blocks { get; set; } = [];
    /// <summary>Rich ore nodes, by the lowest corner of each. The blocks above don't cover them.</summary>
    public List<Vector3I> NodeAnchors { get; set; } = [];

    public LandmarkPlan(Landmark plannedLandmark, Vector3I center)
    {
        Landmark = plannedLandmark;
        Origin = center;
    }

    public void Put(Vector3I offset, BlockId blockId)
    {
        Blocks[Origin + offset] = blockId;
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

    /// <summary>Down from the offset to the ground, so nothing floats on a slope.</summary>
    public void PutSupport(Vector3I offset, BlockId blockId, TerrainShape shape)
    {
        int ground = shape.GetSurfaceHeight(Origin.X + offset.X, Origin.Z + offset.Z);
        for (int y = ground; y < Origin.Y + offset.Y; y++)
        {
            Blocks[new Vector3I(Origin.X + offset.X, y, Origin.Z + offset.Z)] = blockId;
        }
    }

    public bool IsNear(Vector2I column) =>
        ((Vector2)(column - Column)).Length() <= Landmark.Reach;
}
