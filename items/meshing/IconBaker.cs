using System.Collections.Generic;
using System.Threading.Tasks;
using Godot;

namespace VoxelTown;

/// <summary>
/// Renders each block item's 3D mesh into its icon, once, at startup. Each item gets an off-screen
/// SubViewport with its own world, transparent background and flat white ambient light, so the
/// icon shows the block textures with the chunk shader's per-face shading and nothing else.
/// </summary>
public static class IconBaker
{
    public const int IconSize = 128;
    /// <summary>Classic 3/4 view: top, front (+Z) and right (+X) faces visible.</summary>
    public static readonly Vector3 CameraRotationDegrees = new Vector3(-30.0f, 45.0f, 0.0f);
    public const double CameraDistance = 3.0;
    /// <summary>Vertical extent of a unit cube seen from CameraRotationDegrees (~1.57), plus a margin.</summary>
    public const double CameraSize = 1.7;

    public async static Task BakeBlockIcons(Node parent, ItemCatalog items)
    {
        Environment environment = CreateEnvironment();
        Dictionary<ItemDefinition, SubViewport> viewports = [];
        foreach (ItemDefinition item in items.All)
        {
            if (item.LooksLikeBlock && item.Mesh != null)
            {
                SubViewport viewport = CreateViewport(item.Mesh, environment);
                parent.AddChild(viewport);
                viewports[item] = viewport;
            }
        }

        await parent.ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);

        foreach (ItemDefinition item in viewports.Keys)
        {
            SubViewport viewport = viewports[item];
            item.Icon = ImageTexture.CreateFromImage(viewport.GetTexture().GetImage());
            viewport.QueueFree();
        }
    }

    private static SubViewport CreateViewport(Mesh mesh, Environment environment)
    {
        SubViewport viewport = new();
        viewport.Size = new Vector2I(IconSize, IconSize);
        viewport.OwnWorld3D = true;
        viewport.TransparentBg = true;
        viewport.Msaa3D = Viewport.Msaa.Msaa4X;
        viewport.RenderTargetUpdateMode = SubViewport.UpdateMode.Once;

        MeshInstance3D instance = new();
        instance.Mesh = mesh;
        viewport.AddChild(instance);

        Camera3D camera = new();
        camera.Projection = Camera3D.ProjectionType.Orthogonal;
        camera.Size = (float)CameraSize;
        camera.RotationDegrees = CameraRotationDegrees;
        camera.Position = camera.Basis.Z * (float)CameraDistance;
        viewport.AddChild(camera);

        WorldEnvironment worldEnvironment = new();
        worldEnvironment.Environment = environment;
        viewport.AddChild(worldEnvironment);
        return viewport;
    }

    private static Environment CreateEnvironment()
    {
        Environment environment = new();
        environment.BackgroundMode = Environment.BGMode.ClearColor;
        environment.AmbientLightSource = Environment.AmbientSource.Color;
        environment.AmbientLightColor = Colors.White;
        environment.AmbientLightEnergy = 1.0f;
        environment.ReflectedLightSource = Environment.ReflectionSource.Disabled;
        environment.TonemapMode = Environment.ToneMapper.Linear;
        return environment;
    }
}
