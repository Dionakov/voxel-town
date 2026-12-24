using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

public static class BlockMesher
{
    public static readonly ShaderMaterial Material = GD.Load<ShaderMaterial>("res://world/chunks/chunk_material.tres");
    public const int FullLightAo = 3;
    public static readonly Vector3 CenterOffset = new Vector3(0.5f, 0.5f, 0.5f);

    /// <summary>
    /// Same vertex layout as in a chunk (UV2 = texture layer, AO level), so the chunk material draws it
    /// exactly like a block in the world. The block is 1 unit wide and centred on the origin.
    /// </summary>
    public static ArrayMesh MeshBlock(BlockType block)
    {
        List<Vector3> vertices = [];
        List<Vector3> normals = [];
        List<Vector2> uvs = [];
        List<Vector2> uvs2 = [];

        foreach (ModelVertex vertex in ListVertices(block))
        {
            vertices.Add(vertex.Position - CenterOffset);
            normals.Add(vertex.Normal);
            uvs.Add(vertex.Uv);
            uvs2.Add(new Vector2(vertex.TextureLayer, FullLightAo));
        }

        Godot.Collections.Array arrays = [];
        arrays.Resize((int)Mesh.ArrayType.Max);
        arrays[(int)Mesh.ArrayType.Vertex] = vertices.ToArray();
        arrays[(int)Mesh.ArrayType.Normal] = normals.ToArray();
        arrays[(int)Mesh.ArrayType.TexUV] = uvs.ToArray();
        arrays[(int)Mesh.ArrayType.TexUV2] = uvs2.ToArray();
        ArrayMesh mesh = new();
        mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arrays);
        mesh.SurfaceSetMaterial(0, Material);
        return mesh;
    }

    /// <summary>Relative to the lowest corner of the block.</summary>
    /// <param name="turns">For a model, from FacingRules.</param>
    public static IEnumerable<ModelVertex> ListVertices(BlockType block, int turns = 0) =>
        block.Shape == BlockShape.Model
            ? BlockRegistry.GetModel(block.Id, turns)
            : from face in Enumerable.Range(0, CubeFaces.Count)
              from corner in CubeFaces.TrianglesDiagonal02
              select new ModelVertex(
                  CubeFaces.CornerPositions[face][corner],
                  CubeFaces.NormalVectors[face],
                  CubeFaces.CornerUvs[corner],
                  block.FaceTextureLayers[(BlockFace)face]);
}
