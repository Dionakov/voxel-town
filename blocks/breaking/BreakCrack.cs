using Godot;

namespace VoxelTown;

[GlobalClass]
public partial class BreakCrack : MeshInstance3D
{
    private const int BurstSize = 2;
    private const int OreBurstSize = 6;
    /// <summary>How far outside the block center particles spawn (0.5 = on the face), so they don't clip into it.</summary>
    private const double FaceOffset = 0.51;
    /// <summary>
    /// Side of the box of blocks uploaded to the particle shader for collisions, centered on the target.
    /// Particles leaving it stop colliding: they barely travel 2 blocks, so 8 is plenty.
    /// </summary>
    private const int CollisionSize = 8;
    private const int CollisionHalfSize = 4;

    [Export]
    public World World { get; set; } = null!;
    [Export]
    public double ParticleSpeedMin { get; set; } = 1.0;
    [Export]
    public double ParticleSpeedMax { get; set; } = 2.0;

    private GpuParticles3D _particles = null!;
    private Timer _timer = null!;

    private ShaderMaterial ShaderMaterial { get; set; } = null!;
    /// <summary>Color of the block being broken; each burst is emitted with it and keeps it.</summary>
    private Color _burstColor = Colors.White;
    private Vector3I _faceNormal = Vector3I.Back;
    private Vector3I _targetPosition;
    /// <summary>The block that the mesh of the cracks was made for. Null if nothing breaks.</summary>
    private (Vector3I Position, BlockType Type)? _crackedBlock;

    private ShaderMaterial _particleMaterial = null!;
    /// <summary>One R8 image per z slice; reused on every rebuild.</summary>
    private readonly Godot.Collections.Array<Image> _collisionImages = [];
    private readonly ImageTexture3D _collisionTexture = new();
    /// <summary>Block the collision box is centered on; null until the first build.</summary>
    private Vector3I? _collisionCenter;
    private double _lastProgress;

    public override void _Ready()
    {
        _particles = GetNode<GpuParticles3D>("ParticlesEmitter");
        _timer = GetNode<Timer>("BurstTimer");
        TopLevel = true;
        ShaderMaterial = (ShaderMaterial)MaterialOverride;
        _timer.Timeout += () => EmitBurst(BurstSize, _burstColor);
        ShaderMaterial.SetShaderParameter("progress", 0.0);

        for (int z = 0; z < CollisionSize; z++)
        {
            _collisionImages.Add(Image.CreateEmpty(CollisionSize, CollisionSize, false, Image.Format.R8));
        }
        _collisionTexture.Create(Image.Format.R8, CollisionSize, CollisionSize, CollisionSize, false, _collisionImages);
        _particleMaterial = (ShaderMaterial)_particles.ProcessMaterial;
        _particleMaterial.SetShaderParameter("solid_blocks", _collisionTexture);
    }

    /// <summary>
    /// Uploads which blocks around center are solid, for the particle shader's collisions.
    /// 512 lookups: only call it when the target or the blocks around it change.
    /// </summary>
    private void UpdateCollision(Vector3I center)
    {
        _collisionCenter = center;
        Vector3I origin = center - Vector3I.One * CollisionHalfSize;
        for (int z = 0; z < CollisionSize; z++)
        {
            Image image = _collisionImages[z];
            for (int y = 0; y < CollisionSize; y++)
            {
                for (int x = 0; x < CollisionSize; x++)
                {
                    bool solid = World.IsSolid(origin + new Vector3I(x, y, z));
                    image.SetPixel(x, y, solid ? Colors.Red : Colors.Black);
                }
            }
        }
        _collisionTexture.Update(_collisionImages);
        _particleMaterial.SetShaderParameter("solid_origin", origin);
        _particleMaterial.SetShaderParameter("collision_enabled", true);
    }

    public void OnBlockInteractorTargetChanged(VoxelRaycast.Hit? target)
    {
        if (target is VoxelRaycast.Hit hit)
        {
            _faceNormal = hit.Normal;
            _targetPosition = hit.Position;
        }
    }

    private void OnBlockInteractorBreakProgressChanged(Vector3I position, double progress, BlockType? blockType)
    {
        bool isNode = blockType?.ResourceNode != null;
        if (isNode)
        {
            // position is the anchor, underground: particles would be hidden there.
            position = _targetPosition;
        }
        ShowCracks(position, progress, blockType);
        GlobalPosition = position + new Vector3(0.5f, 0.5f, 0.5f);

        if (blockType != null)
        {
            _burstColor = blockType.ParticleColor;
        }

        // Rebuild when aiming at another block, and when breaking stops: if the block just broke,
        // its hole must stop being solid so the particles can fall into it.
        bool brokeOrStopped = progress == 0.0 && _lastProgress > 0.0;
        if (_collisionCenter != position || brokeOrStopped)
        {
            UpdateCollision(position);
        }
        _lastProgress = progress;

        if (progress > 0.0)
        {
            if (_timer.IsStopped())
            {
                _timer.Start();
            }
        }
        else
        {
            _timer.Stop();
        }
    }

    /// <summary>The cracks have the shape of the block, for example of steps.</summary>
    private void ShowCracks(Vector3I position, double progress, BlockType? blockType)
    {
        ShaderMaterial.SetShaderParameter("progress", progress);
        (Vector3I, BlockType)? block = blockType == null ? null : (position, blockType);
        if (block == _crackedBlock)
            return;
        _crackedBlock = block;
        Mesh = blockType != null && CanCrack(blockType) ? BlockMesher.MeshBlock(blockType, side => World.GetBlock(position + side)) : null;
    }

    /// <summary>
    /// Plants are too thin for cracks. Doors, minecarts and resource nodes have a model that moves, so the cracks wouldn't
    /// stay on it.
    /// </summary>
    internal static bool CanCrack(BlockType type) => type.IsChunkMeshed && type.Shape != BlockShape.Cross;

    private void OnBlockInteractorNodeGaveOre(ResourceNodeType node)
    {
        EmitBurst(OreBurstSize, node.CrystalColor);
    }

    private void EmitBurst(int size, Color color)
    {
        Vector3 normal = _faceNormal;
        // The face spans the two axes other than the normal's axis.
        int normalAxis = (int)_faceNormal.Abs().MaxAxisIndex();
        for (int i = 0; i < size; i++)
        {
            Vector3 localPos = normal * (float)FaceOffset;
            for (int axis = 0; axis < 3; axis++)
            {
                if (axis != normalAxis)
                {
                    localPos[axis] = (float)GD.RandRange(-0.5, 0.5);
                }
            }
            Transform3D xform = new(new Basis(), GlobalPosition + localPos);
            Vector3 velocity = normal * (float)GD.RandRange(ParticleSpeedMin, ParticleSpeedMax);
            _particles.EmitParticle(xform, velocity, color, Colors.White,
                (int)GpuParticles3D.EmitFlags.Position | (int)GpuParticles3D.EmitFlags.Velocity | (int)GpuParticles3D.EmitFlags.Color);
        }
    }
}
