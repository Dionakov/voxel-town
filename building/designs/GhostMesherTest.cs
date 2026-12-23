using System.Collections.Generic;
using GdUnit4;
using Godot;
using static GdUnit4.Assertions;

namespace VoxelTown;

[TestSuite]
[RequireGodotRuntime]
public class GhostMesherTest
{
    private const int VerticesPerFace = 6;

    [TestCase]
    public void SkipsTheFacesBetweenTwoBlocks()
    {
        BlockType planks = BlockRegistry.GetByKey("planks");
        ArrayMesh mesh = GhostMesher.MeshBlocks(new Dictionary<Vector3I, BlockType> { [Vector3I.Zero] = planks, [Vector3I.Up] = planks })!;
        AssertThat(mesh.SurfaceGetArrayLen(0)).IsEqual(10 * VerticesPerFace);
        AssertThat(mesh.GetAabb()).IsEqual(new Aabb(Vector3.Zero, new Vector3(1.0f, 2.0f, 1.0f)));
    }

    [TestCase]
    public void NothingToDrawIsNoMesh() =>
        AssertThat(GhostMesher.MeshBlocks(new Dictionary<Vector3I, BlockType> { [Vector3I.Zero] = BlockRegistry.GetType(BlockId.Air) })).IsNull();
}
