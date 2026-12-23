using System.Collections.Generic;
using System.Linq;
using System;
using Godot;

namespace VoxelTown;

public static class BlockMesher
{
    public static readonly ShaderMaterial Material = GD.Load<ShaderMaterial>("res://world/chunks/chunk_material.tres");
    public const int FullLightAo = 3;
    public static readonly Vector3 CenterOffset = new Vector3(0.5f, 0.5f, 0.5f);

    /// <summary>
    /// Same vertex layout as CubeEmitter (UV2 = texture layer, AO level), so the chunk material draws it
    /// exactly like a block in the world. The cube is 1 unit wide and centred on the origin.
    /// </summary>
    public static ArrayMesh MeshBlock(BlockType block)
    {
        List<Vector3> vertices = [];
        List<Vector3> normals = [];
        List<Vector2> uvs = [];
        List<Vector2> uvs2 = [];

        for (int face = 0; face < CubeFaces.Count; face++)
        {
            Vector3 normal = CubeFaces.NormalVectors[face];
            int layer = block.FaceTextureLayers[(BlockFace)face];
            foreach (int corner in CubeFaces.TrianglesDiagonal02)
            {
                vertices.Add(CubeFaces.CornerPositions[face * 4 + corner] - CenterOffset);
                normals.Add(normal);
                uvs.Add(CubeFaces.CornerUvs[corner]);
                uvs2.Add(new Vector2(layer, FullLightAo));
            }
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
}
