using Godot;

namespace VoxelTown;

[Tool]
[GlobalClass]
public partial class Chunk : MeshInstance3D
{
    /// <summary>
    /// Beyond this (blocks, from the camera to the chunk's center), plants aren't drawn. Keep it
    /// a chunk past the plant shader's fade_end: the corners of a chunk are ~14 blocks from its
    /// center, and the shader must have sunk them into the ground first.
    /// </summary>
    public const double PlantDrawDistance = 120.0;

    public Material BlockMaterial { get; set; } = GD.Load<Material>("res://world/chunks/chunk_material.tres");
    public Material PlantMaterial { get; set; } = GD.Load<Material>("res://world/chunks/plant_material.tres");
    public Material WaterMaterial { get; set; } = GD.Load<Material>("res://world/chunks/water_material.tres");

    /// <summary>
    /// The plants have their own instance, because shadows and draw distance are set per instance, not per surface.
    /// </summary>
    private MeshInstance3D _plants;
    private MeshInstance3D _water;

    public Chunk()
    {
        _plants = new MeshInstance3D();
        _plants.Name = "Plants";
        // Too many thin cutout quads for the shadow passes; they still receive shadows.
        _plants.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
        _plants.VisibilityRangeEnd = (float)PlantDrawDistance;
        AddChild(_plants);
        _water = new MeshInstance3D();
        _water.Name = "Water";
        _water.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
        AddChild(_water);
    }

    /// <summary>Main thread only. Builds the arrays too; the World builds them on workers and calls ApplySurfaces().</summary>
    public void Rebuild(ChunkData chunkData, Vector3I chunkPosition = default)
    {
        ApplySurfaces(ChunkMesher.Build(chunkData, chunkPosition));
    }

    /// <summary>
    /// Main thread only: creates the meshes and the collision shape from the surfaces built by ChunkMesher.
    /// (mesh.create_trimesh_shape() would read the mesh back from the RenderingServer, a call that
    /// waits for the main thread: from a worker, that's a deadlock when the main thread waits for it.)
    /// </summary>
    public void ApplySurfaces(ChunkSurfaces surfaces)
    {
        Mesh = ToMesh(surfaces.Blocks, BlockMaterial);
        _plants.Mesh = ToMesh(surfaces.Plants, PlantMaterial);
        _water.Mesh = ToMesh(surfaces.Water, WaterMaterial);

        // Blocks only: plants and water don't collide. The mesh isn't indexed: every 3 vertices are already
        // one collision triangle.
        ConcavePolygonShape3D shape = new();
        if (surfaces.Blocks.Count > 0)
        {
            shape.Data = (Vector3[])surfaces.Blocks[(int)Mesh.ArrayType.Vertex];
        }
        GetNode<CollisionShape3D>("StaticBody3D/CollisionShape3D").Shape = shape;
    }

    private static ArrayMesh? ToMesh(Godot.Collections.Array arrays, Material material)
    {
        if (arrays.Count == 0)
            return null;
        ArrayMesh arrayMesh = new();
        arrayMesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arrays);
        arrayMesh.SurfaceSetMaterial(0, material);
        return arrayMesh;
    }
}
