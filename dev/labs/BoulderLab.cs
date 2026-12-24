using System.Collections.Generic;
using Godot;

namespace VoxelTown;

/// <summary>
/// Every node type side by side, rows by resource, columns by purity (impure, normal, pure).
/// The flat ground stands where the terrain's surface would be.
/// </summary>
public partial class BoulderLab : Node3D
{
    private const int Spacing = 4;

    public override void _Ready()
    {
        List<StringName> kinds = [];
        foreach (BlockType type in BlockRegistry.BlockTypes)
        {
            if (type.ResourceNode == null)
                continue;
            if (!kinds.Contains(type.ResourceNode.Kind))
            {
                kinds.Add(type.ResourceNode.Kind);
            }
            int column = (int)type.ResourceNode.Purity;
            int row = kinds.IndexOf(type.ResourceNode.Kind);
            Vector3I localAnchor = new((column - 1) * Spacing - 1, -1, -row * Spacing);
            AddChild(new Boulder(new Vector3I(type.Id.Value, 0, 0), localAnchor, type));
        }
        AddChild(Ground());
        AddChild(Sun());
        AddChild(Environment());
        Camera3D camera = new();
        camera.Position = new Vector3(0, 6, 6);
        AddChild(camera);
        camera.LookAt(new Vector3(0, 0, -5));
    }

    private static MeshInstance3D Ground()
    {
        PlaneMesh plane = new();
        plane.Size = new Vector2(40, 40);
        StandardMaterial3D material = new();
        material.AlbedoColor = new Color(0.2f, 0.6f, 0.4f);
        plane.Material = material;
        MeshInstance3D ground = new();
        ground.Mesh = plane;
        return ground;
    }

    private static DirectionalLight3D Sun()
    {
        DirectionalLight3D sun = new();
        sun.RotationDegrees = new Vector3(-50, 30, 0);
        sun.ShadowEnabled = true;
        return sun;
    }

    private static WorldEnvironment Environment()
    {
        Environment environment = new();
        environment.BackgroundMode = Godot.Environment.BGMode.Color;
        environment.BackgroundColor = new Color(0.35f, 0.5f, 0.8f);
        environment.AmbientLightSource = Godot.Environment.AmbientSource.Color;
        environment.AmbientLightColor = new Color(0.6f, 0.7f, 0.9f);
        WorldEnvironment worldEnvironment = new();
        worldEnvironment.Environment = environment;
        return worldEnvironment;
    }
}
