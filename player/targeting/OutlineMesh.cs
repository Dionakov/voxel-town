using System.Collections.Generic;
using System.Linq;
using System;
using Godot;

namespace VoxelTown;

public static class OutlineMesh
{
    public static Mesh Build(Vector3 size)
    {
        ArrayMesh arrMesh = new();
        Godot.Collections.Array arrays = [];
        arrays.Resize((int)Mesh.ArrayType.Max);
        List<Vector3> vertices = [
            new Vector3(0, 0, 0),
            new Vector3(1, 0, 0),
            new Vector3(0, 0, 0),
            new Vector3(0, 1, 0),
            new Vector3(1, 1, 0),
            new Vector3(0, 1, 0),
            new Vector3(1, 1, 0),
            new Vector3(1, 0, 0),
            new Vector3(0, 0, 1),
            new Vector3(1, 0, 1),
            new Vector3(0, 0, 1),
            new Vector3(0, 1, 1),
            new Vector3(1, 1, 1),
            new Vector3(0, 1, 1),
            new Vector3(1, 1, 1),
            new Vector3(1, 0, 1),
            new Vector3(0, 0, 0),
            new Vector3(0, 0, 1),
            new Vector3(1, 0, 0),
            new Vector3(1, 0, 1),
            new Vector3(1, 1, 0),
            new Vector3(1, 1, 1),
            new Vector3(0, 1, 0),
            new Vector3(0, 1, 1),
        ];

        for (int i = 0; i < vertices.Count; i++)
        {
            vertices[i] *= size;
        }

        arrays[(int)Mesh.ArrayType.Vertex] = vertices.ToArray();
        arrMesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Lines, arrays);
        return arrMesh;
    }
}
