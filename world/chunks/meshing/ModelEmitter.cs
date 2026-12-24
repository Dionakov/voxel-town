using System.Collections.Generic;
using Godot;

namespace VoxelTown;

/// <summary>
/// Creates the faces of the blocks made of boxes, such as furniture. They are part of the same surface as the
/// cubes, but have no ambient occlusion.
/// </summary>
public static class ModelEmitter
{
    private const int FullLightAo = 3;

    public static void AddModel(this SurfaceEmitter surface, Vector3I local, IEnumerable<ModelVertex> vertices)
    {
        foreach (ModelVertex vertex in vertices)
        {
            surface.AddVertex(local + vertex.Position, vertex.Normal, vertex.Uv, new Vector2(vertex.TextureLayer, FullLightAo));
        }
    }
}
