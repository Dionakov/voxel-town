using Godot;

namespace VoxelTown;

/// <summary>
/// Draws the scaffolding. It isn't part of the mesh of its chunk, because that mesh is also what people bump into.
/// </summary>
public partial class ScaffoldingView : Node3D
{
    /// <summary>In blocks.</summary>
    private const float VisibleDistance = 128.0f;

    public ScaffoldingView(Fixtures fixtures)
    {
        Mesh mesh = BlockMesher.MeshBlock(BlockRegistry.GetByKey("scaffolding"));
        new FixtureNodes<MeshInstance3D>(
            this,
            "scaffolding",
            (position, _) => new MeshInstance3D { Mesh = mesh, Position = position + BlockMesher.CenterOffset, VisibilityRangeEnd = VisibleDistance })
            .Follow(fixtures);
    }
}
