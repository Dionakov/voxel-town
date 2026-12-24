using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>
/// Shows the air effect of the biome where the player stands, and tints the sky. Nothing falls through a roof,
/// because a collider that sees the blocks from above stops the particles.
/// </summary>
[GlobalClass]
public partial class BiomeAir : Node3D
{
    public const double CheckSeconds = 0.5;
    public static readonly Vector3 Area = new Vector3(16, 8, 16);
    /// <summary>
    /// The collider only moves after the player has moved this far, because each move renders it again. In blocks.
    /// </summary>
    public const double ColliderStep = 2.0;
    /// <summary>The effects stop when the player is deeper than this below the surface, in blocks.</summary>
    public const int MaxDepth = 4;
    public const double SkyChangePerSecond = 0.4;
    public const double NightEnd = 0.23;
    public const double NightStart = 0.77;

    [Export]
    public World World { get; set; } = null!;
    [Export]
    public Player Player { get; set; } = null!;
    [Export]
    public TimeOfDay TimeOfDay { get; set; } = null!;
    [Export]
    public DaySky DaySky { get; set; } = null!;

    private GpuParticlesCollisionHeightField3D _collider = null!;

    private readonly Dictionary<AirEffect, GpuParticles3D> _emitters = [];
    private double _secondsSinceCheck = CheckSeconds;
    private Color _skyTint = Colors.Transparent;
    private bool _isPrepared;

    public override void _Ready() => _collider = GetNode<GpuParticlesCollisionHeightField3D>("Collider");

    /// <summary>
    /// Plays every effect behind the loading screen. Drawing an effect for the first time compiles its shaders, which
    /// would otherwise freeze the game for about a second at the border of a biome.
    /// </summary>
    public void PlayAllWhileLoading(IEnumerable<BiomeDefinition> biomes)
    {
        foreach (AirEffect effect in biomes.Select(biome => biome.AirEffect).OfType<AirEffect>().Distinct())
        {
            _emitters[effect] = CreateEmitter(effect);
            _emitters[effect].GlobalPosition = Player.Position;
        }
    }

    public override void _Process(double delta)
    {
        _secondsSinceCheck += delta;
        DaySky.Tint = DaySky.Tint.Lerp(_skyTint, (float)Mathf.Min(delta * SkyChangePerSecond, 1.0));
        if (World.IsLoading || _secondsSinceCheck < CheckSeconds)
            return;
        _secondsSinceCheck = 0.0;
        _collider.GlobalPosition = Player.Position.Snapped(Vector3.One * (float)ColliderStep);
        _skyTint = World.GetBiome(WorldCoords.WorldToBlock(Player.Position)).SkyTint;
        if (!_isPrepared)
        {
            HideAll();
            _isPrepared = true;
        }
        AirEffect? current = GetEffectOrNull();
        foreach ((AirEffect effect, GpuParticles3D emitter) in _emitters)
        {
            emitter.GlobalPosition = Player.Position;
            if (effect == current && !emitter.Visible)
            {
                emitter.Show();
                emitter.Restart();
            }
            emitter.Emitting = effect == current;
        }
    }

    private void HideAll()
    {
        foreach (GpuParticles3D emitter in _emitters.Values)
        {
            emitter.Hide();
        }
    }

    private AirEffect? GetEffectOrNull()
    {
        Vector3I block = WorldCoords.WorldToBlock(Player.Position);
        if (block.Y < World.TerrainGenerator.GetSurfaceHeight(block.X, block.Z) - MaxDepth)
            return null;
        AirEffect? effect = World.GetBiome(block).AirEffect;
        bool isNight = TimeOfDay.DayProgress < NightEnd || TimeOfDay.DayProgress > NightStart;
        return effect != null && effect.IsNightOnly && !isNight ? null : effect;
    }

    private GpuParticles3D CreateEmitter(AirEffect effect)
    {
        ParticleProcessMaterial movement = new();
        movement.EmissionShape = ParticleProcessMaterial.EmissionShapeEnum.Box;
        movement.EmissionBoxExtents = Area;
        // Start upwind, so that the particles pass by the player.
        movement.EmissionShapeOffset = -effect.Velocity * (float)effect.LifetimeSeconds / 2.0f;
        movement.Direction = effect.Velocity.Normalized();
        movement.Spread = 10.0f;
        movement.InitialVelocityMin = effect.Velocity.Length() * 0.8f;
        movement.InitialVelocityMax = effect.Velocity.Length() * 1.2f;
        movement.Gravity = Vector3.Zero;
        movement.TurbulenceEnabled = effect.Wander > 0.0;
        movement.TurbulenceNoiseStrength = (float)effect.Wander;
        movement.TurbulenceInfluenceMin = 0.02f;
        movement.TurbulenceInfluenceMax = 0.08f;
        movement.ScaleMin = 0.6f;
        movement.CollisionMode = ParticleProcessMaterial.CollisionModeEnum.HideOnContact;

        StandardMaterial3D look = new();
        look.AlbedoColor = effect.Color;
        look.BillboardMode = BaseMaterial3D.BillboardModeEnum.Enabled;
        look.BillboardKeepScale = true;
        // Fade out the particles close to the camera, because they would hide the view.
        look.DistanceFadeMode = BaseMaterial3D.DistanceFadeModeEnum.PixelDither;
        look.DistanceFadeMinDistance = 1.0f;
        look.DistanceFadeMaxDistance = 3.0f;
        if (effect.Glow > 0.0)
        {
            look.EmissionEnabled = true;
            look.Emission = effect.Color;
            look.EmissionEnergyMultiplier = (float)effect.Glow;
        }

        QuadMesh quad = new();
        quad.Size = Vector2.One * (float)effect.Size;
        quad.Material = look;

        GpuParticles3D emitter = new();
        emitter.Amount = effect.Amount;
        emitter.Lifetime = effect.LifetimeSeconds;
        emitter.ProcessMaterial = movement;
        emitter.DrawPass1 = quad;
        emitter.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
        emitter.VisibilityAabb = new Aabb(-Area * 2.0f, Area * 4.0f);
        emitter.CollisionBaseSize = (float)effect.Size;
        AddChild(emitter);
        return emitter;
    }
}
