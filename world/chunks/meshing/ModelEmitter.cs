using Godot;

namespace VoxelTown;

/// <summary>Blocks made of boxes: furniture. Drawn and touched like cubes, so in the same surface, without shadows in the corners.</summary>
public static class ModelEmitter
{
    private const int FullLightAo = 3;

    public static void AddModel(this SurfaceEmitter surface, Vector3I local, BlockId blockId, int turns)
    {
        foreach (ModelVertex vertex in BlockRegistry.GetModel(blockId, turns))
        {
            surface.AddVertex(local + vertex.Position, vertex.Normal, vertex.Uv, new Vector2(vertex.TextureLayer, FullLightAo));
        }
    }
}
