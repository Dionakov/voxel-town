using Godot;

namespace VoxelTown;

/// <summary>Small cubes of smoke that rise, grow and fade.</summary>
public partial class Smoke : GpuParticles3D
{
    private const int CubeCount = 24;
    private const double SecondsInAir = 7.0;
    /// <summary>In blocks. It is seen from far away, to find the way home.</summary>
    private const float VisibleDistance = 200.0f;
    private const float CubeSize = 0.5f;
    private const float RiseSpeed = 0.8f;
    private static readonly Vector3 Wind = new(0.05f, 0.0f, 0.03f);
    private static readonly Color SmokeColor = new("d8d4cf");

    /// <summary>The same for all smoke, because each material has to be prepared by the graphics card.</summary>
    private static readonly ParticleProcessMaterial Movement = MakeMovement();
    private static readonly BoxMesh Cube = MakeCube();

    public bool BurnsAlways { get; }

    public Smoke(bool burnsAlways)
    {
        BurnsAlways = burnsAlways;
        Emitting = false;
        Amount = CubeCount;
        Lifetime = SecondsInAir;
        ProcessMaterial = Movement;
        DrawPass1 = Cube;
        CastShadow = ShadowCastingSetting.Off;
        VisibilityRangeEnd = VisibleDistance;
        VisibilityAabb = new Aabb(new Vector3(-3.0f, -1.0f, -3.0f), new Vector3(8.0f, 10.0f, 8.0f));
    }

    private static ParticleProcessMaterial MakeMovement() => new()
    {
        EmissionShape = ParticleProcessMaterial.EmissionShapeEnum.Box,
        EmissionBoxExtents = new Vector3(0.12f, 0.0f, 0.12f),
        Direction = Vector3.Up,
        Spread = 8.0f,
        InitialVelocityMin = RiseSpeed * 0.8f,
        InitialVelocityMax = RiseSpeed * 1.2f,
        Gravity = Wind,
        AngleMin = 0.0f,
        AngleMax = 90.0f,
        ScaleMin = 0.7f,
        ScaleMax = 1.2f,
        ScaleCurve = new CurveTexture { Curve = MakeCurve((0.0f, 0.3f), (0.5f, 0.8f), (1.0f, 1.0f)) },
        AlphaCurve = new CurveTexture { Curve = MakeCurve((0.0f, 0.0f), (0.1f, 0.7f), (0.5f, 0.45f), (1.0f, 0.0f)) },
    };

    private static Curve MakeCurve(params (float Time, float Value)[] points)
    {
        Curve curve = new();
        foreach ((float time, float value) in points)
        {
            curve.AddPoint(new Vector2(time, value));
        }
        return curve;
    }

    private static BoxMesh MakeCube() => new()
    {
        Size = CubeSize * Vector3.One,
        Material = new StandardMaterial3D
        {
            AlbedoColor = SmokeColor,
            VertexColorUseAsAlbedo = true,
            Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
            Roughness = 1.0f,
        },
    };
}
