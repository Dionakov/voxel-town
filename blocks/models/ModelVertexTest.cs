using System.Linq;
using GdUnit4;
using Godot;
using static GdUnit4.Assertions;

namespace VoxelTown;

[TestSuite]
[RequireGodotRuntime]
public class ModelVertexTest
{
    [TestCase]
    public void AFullBoxLooksLikeACube()
    {
        ModelVertex[] vertices = ModelVertex.ListFrom([Box(Vector3.Zero, Vector3.One * 16.0f)]);
        AssertThat(vertices).HasSize(CubeFaces.Count * 6);
        for (int index = 0; index < vertices.Length; index++)
        {
            int face = index / 6;
            int corner = CubeFaces.TrianglesDiagonal02[index % 6];
            AssertThat(vertices[index]).IsEqual(new ModelVertex(
                CubeFaces.CornerPositions[face][corner], CubeFaces.NormalVectors[face], CubeFaces.CornerUvs[corner], TextureLayer: 9));
        }
    }

    [TestCase]
    public void ASlabShowsTheMatchingPartOfItsTile()
    {
        ModelVertex[] front = ModelVertex.ListFrom([Box(new Vector3(0, 12, 0), new Vector3(16, 16, 16))])
            .Where(vertex => vertex.Normal == Vector3.Back).ToArray();
        AssertThat(front.Min(vertex => vertex.Uv.Y)).IsEqual(0.0f);
        AssertThat(front.Max(vertex => vertex.Uv.Y)).IsEqual(0.25f);
        AssertThat(front.Min(vertex => vertex.Position.Y)).IsEqual(0.75f);
    }

    [TestCase]
    public void OnlyTheBoxesThatGlowCarryTheGlowFlag()
    {
        ModelBox flame = Box(Vector3.Zero, Vector3.One);
        flame.Glows = true;
        int[] layers = ModelVertex.ListFrom([flame, Box(Vector3.Zero, Vector3.One)]).Select(vertex => vertex.TextureLayer).Distinct().ToArray();
        AssertThat(layers).ContainsExactly(9 + BlockRegistry.GlowFlag, 9);
    }

    private static ModelBox Box(Vector3 from, Vector3 to) => new() { From = from, To = to, TextureLayer = 9 };
}
