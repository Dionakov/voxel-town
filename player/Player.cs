using Godot;

namespace VoxelTown;

[GlobalClass]
public partial class Player : CharacterBody3D, ISavedPart
{
    [Signal]
    public delegate void ChunkPositionChangedEventHandler(Vector3I old, Vector3I @new);
    [Signal]
    public delegate void BiomeChangedEventHandler(BiomeDefinition old, BiomeDefinition @new);
    [Signal]
    public delegate void IsOnFloorChangedEventHandler(bool isOnFloor);
    [Signal]
    public delegate void SprintStartEventHandler();
    [Signal]
    public delegate void SprintEndEventHandler();

    [Export]
    public double JumpHeight { get; set; } = 1.25;
    [Export]
    public double Gravity { get; set; } = 30;
    [Export]
    public double WalkSpeed { get; set; } = 4.3;
    [Export]
    public double SprintSpeedRelative { get; set; } = 1.3;
    [Export]
    public double GroundAcceleration { get; set; } = 30;
    [Export]
    public double AirAcceleration { get; set; } = 15;
    [Export]
    public bool IsFlyMode { get; set; }
    [Export]
    public double FlightVerticalSpeed { get; set; } = 4.3;
    [Export]
    public double SwimSpeedRelative { get; set; } = 0.6;
    [Export]
    public double SwimRiseSpeed { get; set; } = 3.5;
    /// <summary>Enough to get out over a bank 2 blocks above the feet.</summary>
    [Export]
    public double SwimClimbHeight { get; set; } = 2.1;
    [Export]
    public double SinkSpeed { get; set; } = 2.0;
    [Export]
    public double LateJumpSeconds { get; set; } = 0.1;
    [Export]
    public double EarlyJumpSeconds { get; set; } = 0.1;
    [Export]
    public FirstPersonCamera FirstPersonCamera { get; set; }
    [Export]
    public World World { get; set; }

    public Camera3D Camera { get; set; }
    public bool IsFrozen { get; set; }
    public Inventory Inventory { get; set; }

    private bool _previousIsOnFloor;
    private bool _isSprinting;
    private Vector3I _chunkPosition;
    private BiomeDefinition _biome;

    public override void _Ready()
    {
        GetNode<Timer>("LateJumpTimer").WaitTime = LateJumpSeconds;
        GetNode<Timer>("EarlyJumpTimer").WaitTime = EarlyJumpSeconds;
        Camera = (Camera3D)FirstPersonCamera.FindChild("Camera3D");
    }

    public void Respawn(Vector3 spawnPosition)
    {
        Position = spawnPosition;
        _chunkPosition = WorldCoords.WorldToChunk(Position);
        ResetPhysicsInterpolation();
    }

    /// <summary>For the save: plain data.</summary>
    public Godot.Collections.Dictionary ExportData() =>
        new() { ["position"] = new Godot.Collections.Array { Position.X, Position.Y, Position.Z }, ["is_fly_mode"] = IsFlyMode };

    public void ImportData(Godot.Collections.Dictionary data)
    {
        Variant savedPosition = data.GetValueOrDefault("position");
        if (savedPosition.VariantType == Variant.Type.Array && savedPosition.AsGodotArray().Count == 3)
        {
            Respawn(new Vector3((float)savedPosition.AsGodotArray()[0], (float)savedPosition.AsGodotArray()[1], (float)savedPosition.AsGodotArray()[2]));
        }
        else
        {
            GD.PushWarning($"Player: unreadable saved position {savedPosition}, not moved");
        }
        IsFlyMode = data.GetValueOrDefault("is_fly_mode", false);
    }

    /// <summary>Not frozen by loading, and the mouse isn't freed by a menu.</summary>
    public bool CanAct() => Input.MouseMode == Input.MouseModeEnum.Captured && !IsFrozen;

    public bool OverlapsBlock(Vector3I blockPosition)
    {
        Vector3 size = ((BoxShape3D)GetNode<CollisionShape3D>("CollisionShape3D").Shape).Size;
        Aabb body = new Aabb(GetNode<CollisionShape3D>("CollisionShape3D").GlobalPosition - size / 2.0f, size);
        return body.Intersects(new Aabb((Vector3)blockPosition, Vector3.One));
    }

    public ItemDefinition SelectedItem()
    {
        ItemStack selectedStack = Inventory.GetSelected();
        return selectedStack != null ? selectedStack.Item : null;
    }

    /// <summary>Water reaches the hips.</summary>
    public bool IsSwimming() => World.IsWater(WorldCoords.WorldToBlock(Position + Vector3.Up * 0.8f));

    /// <summary>Built from the exported values each time, so changing them in the inspector works while playing.</summary>
    private MovementRules GetRules() => new()
    {
        Gravity = Gravity,
        JumpHeight = JumpHeight,
        WalkSpeed = WalkSpeed,
        SprintSpeedRelative = SprintSpeedRelative,
        GroundAcceleration = GroundAcceleration,
        AirAcceleration = AirAcceleration,
        FlightVerticalSpeed = FlightVerticalSpeed,
        SwimSpeedRelative = SwimSpeedRelative,
        SwimRiseSpeed = SwimRiseSpeed,
        SwimClimbHeight = SwimClimbHeight,
        SinkSpeed = SinkSpeed,
    };

    public override void _PhysicsProcess(double delta)
    {
        bool canMove = CanAct();
        // Updated every tick, even without the mouse, so a missed press/release edge can't leave it stuck
        SetSprinting(canMove && Input.IsActionPressed("sprint"));
        UpdateVelocity(canMove, delta);
        if (canMove)
        {
            HandleHotbarKeys();
            HandleMovementKeys();
        }
        MoveAndSlide();

        // Read after move_and_slide(): that's the call that updates isOnFloor()
        bool newIsOnFloor = IsOnFloor();
        if (_previousIsOnFloor != newIsOnFloor)
        {
            EmitSignal(SignalName.IsOnFloorChanged, newIsOnFloor);
            _previousIsOnFloor = newIsOnFloor;
        }

        Vector3I newChunkPosition = WorldCoords.WorldToChunk(Position);
        if (newChunkPosition != _chunkPosition)
        {
            EmitSignal(SignalName.ChunkPositionChanged, _chunkPosition, newChunkPosition);
            _chunkPosition = newChunkPosition;
        }

        BiomeDefinition newBiome = World.GetBiome(WorldCoords.WorldToBlock(Position));
        if (newBiome != _biome)
        {
            EmitSignal(SignalName.BiomeChanged, _biome, newBiome);
            _biome = newBiome;
        }
    }

    private void UpdateVelocity(bool canMove, double delta)
    {
        MovementInput input = new(
            canMove ? GetMoveDirection() : Vector3.Zero,
            _isSprinting,
            canMove && Input.IsActionPressed("jump"),
            Input.GetAxis("fly_lower", "fly_higher"));
        MovementState state = new(Velocity, IsOnFloor(), IsOnWall(), IsFlyMode, IsSwimming());
        Vector3 velocity = GetRules().GetNextVelocity(state, input, delta);
        Velocity = IsFrozen ? velocity with { Y = 0.0f } : velocity;
    }

    /// <summary>Horizontal, relative to where the camera looks.</summary>
    private Vector3 GetMoveDirection()
    {
        Vector2 input = Input.GetVector("move_left", "move_right", "move_forward", "move_back");
        Vector3 forward = Flatten(-Camera.GlobalBasis.Z);
        Vector3 right = Flatten(Camera.GlobalBasis.X);
        return right * input.X - forward * input.Y;
    }

    private static Vector3 Flatten(Vector3 direction) => (direction with { Y = 0.0f }).Normalized();

    private void HandleHotbarKeys()
    {
        // Independent checks: two keys pressed on the same tick are both handled
        for (int hotbarI = 0; hotbarI < Inventory.HotbarSize; hotbarI++)
        {
            if (Input.IsActionJustPressed($"hotbar_{(hotbarI + 1)}"))
            {
                Inventory.SelectedSlot = hotbarI;
            }
        }

        if (Input.IsActionJustPressed("hotbar_next"))
        {
            Inventory.NextSelected();
        }
        else if (Input.IsActionJustPressed("hotbar_previous"))
        {
            Inventory.PreviousSelected();
        }
    }

    private void HandleMovementKeys()
    {
        if (Input.IsActionJustPressed("toggle_fly_mode"))
        {
            IsFlyMode = !IsFlyMode;
        }

        if (!IsFlyMode && Input.IsActionJustPressed("jump"))
        {
            if (IsOnFloor() || !GetNode<Timer>("LateJumpTimer").IsStopped())
            {
                if (!IsOnFloor())
                {
                    GetNode<Timer>("LateJumpTimer").Stop();
                }
                Velocity = GetRules().Jump(Velocity);
            }
            else
            {
                GetNode<Timer>("EarlyJumpTimer").Start();
            }
        }
    }

    /// <summary>Emits SprintStart / SprintEnd only when the state actually changes.</summary>
    private void SetSprinting(bool isSprinting)
    {
        if (isSprinting == _isSprinting)
            return;
        _isSprinting = isSprinting;
        if (isSprinting)
        {
            EmitSignal(SignalName.SprintStart);
        }
        else
        {
            EmitSignal(SignalName.SprintEnd);
        }
    }

    private void OnIsOnFloorChanged(bool isOnFloor)
    {
        if (!isOnFloor && Velocity.Y <= 0)
        {
            GetNode<Timer>("LateJumpTimer").Start();
        }
        else if (isOnFloor && !GetNode<Timer>("EarlyJumpTimer").IsStopped())
        {
            Velocity = GetRules().Jump(Velocity);
            GetNode<Timer>("EarlyJumpTimer").Stop();
        }
    }

    private void OnWorldLoading()
    {
        IsFrozen = true;
    }

    private void OnWorldLoaded(World _loadedWorld)
    {
        IsFrozen = false;
    }
}
