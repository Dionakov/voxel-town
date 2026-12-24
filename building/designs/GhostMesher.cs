using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>Creates one see-through mesh for blocks that aren't built yet.</summary>
public static class GhostMesher
{
    private static readonly Material GhostMaterial = GD.Load<Material>("res://building/designs/ghost_material.tres");

    /// <summary>Null when there is nothing to draw.</summary>
    public static ArrayMesh? MeshBlocks(IReadOnlyDictionary<Vector3I, BlockType> blocks)
    {
        List<Vector3> vertices = [];
        List<Vector3> normals = [];
        List<Vector2> uvs = [];
        List<Vector2> layers = [];
        foreach ((Vector3I cell, BlockType type) in blocks)
        {
            if (type.Id == BlockId.Air)
                continue;
            foreach (ModelVertex vertex in BlockMesher.ListVertices(type, offset => GetBlock(cell + offset)).Where(vertex => !IsHidden(cell, type, vertex.Normal)))
            {
                vertices.Add(cell + vertex.Position);
                normals.Add(vertex.Normal);
                uvs.Add(vertex.Uv);
                layers.Add(new Vector2(vertex.TextureLayer, 0.0f));
            }
        }
        if (vertices.Count == 0)
            return null;
        Godot.Collections.Array arrays = [];
        arrays.Resize((int)Mesh.ArrayType.Max);
        arrays[(int)Mesh.ArrayType.Vertex] = vertices.ToArray();
        arrays[(int)Mesh.ArrayType.Normal] = normals.ToArray();
        arrays[(int)Mesh.ArrayType.TexUV] = uvs.ToArray();
        arrays[(int)Mesh.ArrayType.TexUV2] = layers.ToArray();
        ArrayMesh mesh = new();
        mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arrays);
        mesh.SurfaceSetMaterial(0, GhostMaterial);
        return mesh;

        BlockId GetBlock(Vector3I cell) => blocks.GetValueOrDefault(cell)?.Id ?? BlockId.Air;

        bool IsHidden(Vector3I cell, BlockType type, Vector3 normal) =>
            type.Shape == BlockShape.Cube && blocks.TryGetValue(cell + (Vector3I)normal, out BlockType? neighbor) && neighbor.IsOpaque;
    }
}
