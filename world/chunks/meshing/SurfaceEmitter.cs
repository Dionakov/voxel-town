using System.Collections.Generic;
using System.Linq;
using System;
using Godot;

namespace VoxelTown;

/// <summary>The vertex arrays of one mesh surface, filled by a subclass. Pure data, safe on a worker thread.</summary>
public class SurfaceEmitter
{
    protected List<Vector3> _vertices = [];
    protected List<Vector3> _normals = [];
    protected List<Vector2> _uvs = [];
    /// <summary>Meaning depends on the surface's shader (see subclasses).</summary>
    protected List<Vector2> _uvs2 = [];

    public bool IsEmpty() => _vertices.Count == 0;

    /// <summary>Indexed by Mesh.ARRAY_*, or an empty Array when there is nothing to draw.</summary>
    public Godot.Collections.Array ToArrays()
    {
        if (IsEmpty())
            return [];
        Godot.Collections.Array arrays = [];
        arrays.Resize((int)Mesh.ArrayType.Max);
        arrays[(int)Mesh.ArrayType.Vertex] = _vertices.ToArray();
        arrays[(int)Mesh.ArrayType.Normal] = _normals.ToArray();
        arrays[(int)Mesh.ArrayType.TexUV] = _uvs.ToArray();
        arrays[(int)Mesh.ArrayType.TexUV2] = _uvs2.ToArray();
        return arrays;
    }
}
