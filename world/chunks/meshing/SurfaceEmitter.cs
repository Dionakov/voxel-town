using System.Collections.Generic;
using Godot;

namespace VoxelTown;

/// <summary>The vertices of one mesh surface, added by a subclass. Pure data, safe on a worker thread.</summary>
public abstract class SurfaceEmitter
{
    private readonly List<Vector3> _vertices = [];
    private readonly List<Vector3> _normals = [];
    private readonly List<Vector2> _uvs = [];
    private readonly List<Vector2> _uvs2 = [];

    /// <summary>uv2: its meaning depends on the surface's shader (see subclasses).</summary>
    protected void AddVertex(Vector3 position, Vector3 normal, Vector2 uv, Vector2 uv2)
    {
        _vertices.Add(position);
        _normals.Add(normal);
        _uvs.Add(uv);
        _uvs2.Add(uv2);
    }

    /// <summary>Indexed by Mesh.ArrayType, or an empty Array when there is nothing to draw.</summary>
    public Godot.Collections.Array ToArrays()
    {
        if (_vertices.Count == 0)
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
