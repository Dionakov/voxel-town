using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

public static class BlockMesher
{
    private static readonly ShaderMaterial Material = GD.Load<ShaderMaterial>("res://world/chunks/chunk_material.tres");
    private const int FullLightAo = 3;
    public static readonly Vector3 CenterOffset = new(0.5f, 0.5f, 0.5f);

    /// <summary>
    /// Same vertex layout as in a chunk (UV2 = texture layer, AO level), so the chunk material draws it
    /// exactly like a block in the world. The block is 1 unit wide and centred on the origin.
    /// </summary>
    public static ArrayMesh MeshBlock(BlockType block) => MeshBlock(block, side => GetNeighborInHand(block, side));

    /// <summary>The same mesh, for a block with these neighbors.</summary>
    public static ArrayMesh MeshBlock(BlockType block, Func<Vector3I, BlockId> getNeighbor)
    {
        List<Vector3> vertices = [];
        List<Vector3> normals = [];
        List<Vector2> uvs = [];
        List<Vector2> uvs2 = [];

        foreach (ModelVertex vertex in ListVertices(block, getNeighbor))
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

    /// <summary>
    /// The neighbor to draw the block with. A fence that stands alone is only a post, so it is drawn as
    /// part of a row to be recognizable.
    /// </summary>
    private static BlockId GetNeighborInHand(BlockType block, Vector3I side) =>
        block.JoinsWalls && side.X != 0 && side.Y == 0 ? block.Id : BlockId.Air;

    /// <summary>The triangles of the block, relative to its lowest corner.</summary>
    public static IEnumerable<ModelVertex> ListVertices(BlockType block, Func<Vector3I, BlockId> getNeighbor) =>
        block.Shape == BlockShape.Model
            ? BlockModel.ListVertices(block.Id, getNeighbor)
            : from face in Enumerable.Range(0, CubeFaces.Count)
              from corner in CubeFaces.TrianglesDiagonal02
              select new ModelVertex(
                  CubeFaces.CornerPositions[face][corner],
                  CubeFaces.NormalVectors[face],
                  CubeFaces.CornerUvs[corner],
                  block.FaceTextureLayers[(BlockFace)face]);
}
