using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>A hat made of boxes, in the units of the head: it is 8 wide and 8 high.</summary>
[GlobalClass]
public partial class Hat : Resource
{
    /// <summary>The boxes, measured from the middle of the neck. The face looks towards +Z.</summary>
    [Export]
    public Godot.Collections.Array<Aabb> Boxes { get; set; } = [];
    /// <summary>One color for each box.</summary>
    [Export]
    public Color[] Colors { get; set; } = [];

    /// <summary>The file name without extension. Saves use it, so don't rename the files.</summary>
    public string Id => ResourcePath.GetFile().GetBaseName();

    /// <summary>Null until CreateMesh() is called. Villagers with the same hat share its mesh.</summary>
    private ArrayMesh? _mesh;

    public Mesh GetMesh() => _mesh ??= CreateMesh();

    private ArrayMesh CreateMesh()
    {
        ArrayMesh mesh = new();
        foreach ((Aabb box, Color color) in Boxes.Zip(Colors))
        {
            SurfaceTool surface = new();
            surface.AppendFrom(new BoxMesh { Size = box.Size }, 0, new Transform3D(Basis.Identity, box.GetCenter()));
            surface.SetMaterial(new StandardMaterial3D { AlbedoColor = color, Roughness = 1.0f, MetallicSpecular = 0.0f });
            surface.Commit(mesh);
        }
        return mesh;
    }
}
