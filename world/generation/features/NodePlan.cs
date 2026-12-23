using Godot;

namespace VoxelTown;

/// <summary>A resource node to draw. Anchor: its lowest corner. BlockId: the block at the anchor, which tells the kind and the purity.</summary>
public record NodePlan(Vector3I Anchor, BlockId BlockId)
{
    public Vector2I Column => new(Anchor.X, Anchor.Z);

    public bool IsFootprintWithin(int maxBlocks, Vector2I column)
    {
        Vector2I first = Column - Vector2I.One * maxBlocks;
        Vector2I last = Column + new Vector2I(NodeFootprint.Size.X - 1, NodeFootprint.Size.Z - 1) + Vector2I.One * maxBlocks;
        return column == column.Clamp(first, last);
    }
}
