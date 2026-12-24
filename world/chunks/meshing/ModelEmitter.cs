using System.Collections.Generic;
using Godot;

namespace VoxelTown;

/// <summary>Blocks made of boxes: furniture. Drawn and touched like cubes, so in the same surface, without shadows in the corners.</summary>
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
