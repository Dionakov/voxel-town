using Godot;

namespace VoxelTown;

[GlobalClass]
public partial class Player : CharacterBody3D, IFighter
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
    /// <summary>The highest step that the player climbs without a jump, in blocks.</summary>
    [Export]
    public double StepHeight { get; set; } = 0.3;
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
    /// <summary>How high the player can climb out of the water, in blocks: enough for a bank 2 blocks above the feet.</summary>
    [Export]
    public double SwimClimbHeight { get; set; } = 2.1;
    [Export]
    public double SinkSpeed { get; set; } = 2.0;
    [Export]
    public double ClimbSpeed { get; set; } = 4.0;
    [Export]
    public double LateJumpSeconds { get; set; } = 0.1;
    [Export]
    public double EarlyJumpSeconds { get; set; } = 0.1;
    [Export]
    public FirstPersonCamera FirstPersonCamera { get; set; } = null!;
    [Export]
    public World World { get; set; } = null!;

    private const double SecondsToHeal = 5.0 * 60.0;
    /// <summary>
    /// How far below the feet scaffolding still holds the player, in blocks. It is more than they climb in one tick, so that
    /// they don't fall back at the top.
    /// </summary>
    private const float ClimbableDepth = 0.1f;

    public Camera3D Camera { get; set; } = null!;
    public bool IsFrozen { get; set; }
    public Inventory Inventory { get; set; } = null!;
    public Hunger Hunger { get; } = new();
    public Health Health { get; } = new();

    private bool _previousIsOnFloor;
    private bool _isSprinting;
    private Vector3I _chunkPosition;
    private BiomeDefinition _biome = null!;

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

    public PlayerState GetState() => new(Position, IsFlyMode, Hunger.Food, Health.GetState());

    public void Restore(PlayerState state)
    {
        Respawn(state.Position);
        IsFlyMode = state.IsFlyMode;
        Hunger.Restore(state.Food);
        if (state.Health != null)
        {
            Health.Restore(state.Health);
        }
    }

    /// <summary>Whether the player can move and act. They can't while the world loads or while a menu has the mouse.</summary>
    public bool CanAct() => Input.MouseMode == Input.MouseModeEnum.Captured && !IsFrozen;

    public bool OverlapsBlock(Vector3I blockPosition)
    {
        Vector3 size = ((BoxShape3D)GetNode<CollisionShape3D>("CollisionShape3D").Shape).Size;
        Aabb body = new(GetNode<CollisionShape3D>("CollisionShape3D").GlobalPosition - size / 2.0f, size);
        return body.Intersects(new Aabb(blockPosition, Vector3.One));
    }

    public ItemDefinition? SelectedItem() => Inventory.GetSelected()?.Item;

    /// <summary>Whether the water reaches the hips.</summary>
    public bool IsSwimming() => World.IsWater(WorldCoords.WorldToBlock(Position + Vector3.Up * 0.8f));

    private Climbing GetClimbing()
    {
        if (IsClimbable(Position))
            return Climbing.Inside;
        return IsClimbable(Position + ClimbableDepth * Vector3.Down) ? Climbing.OnTop : Climbing.No;

        bool IsClimbable(Vector3 position) => BlockRegistry.GetType(World.GetBlock(WorldCoords.WorldToBlock(position))).IsClimbable;
    }

    private double GetGroundSpeedRatio() => BlockRegistry.GetType(World.GetBlock(WorldCoords.WorldToBlock(Position + 0.5f * Vector3.Down))).WalkSpeedRatio;

    /// <summary>Built from the exported values each time, so changing them in the inspector works while playing.</summary>
    private MovementRules GetRules() => new()
    {
        Gravity = Gravity,
        JumpHeight = JumpHeight,
        WalkSpeed = WalkSpeed * Hunger.SpeedRatio * GetGroundSpeedRatio(),
        SprintSpeedRelative = SprintSpeedRelative,
        GroundAcceleration = GroundAcceleration,
        AirAcceleration = AirAcceleration,
        FlightVerticalSpeed = FlightVerticalSpeed,
        SwimSpeedRelative = SwimSpeedRelative,
        SwimRiseSpeed = SwimRiseSpeed,
        SwimClimbHeight = SwimClimbHeight,
        SinkSpeed = SinkSpeed,
        ClimbSpeed = ClimbSpeed,
    };

    public override void _PhysicsProcess(double delta)
    {
        bool canMove = CanAct();
        // Updated every tick, even without the mouse, so a missed press/release edge can't leave it stuck
        SetSprinting(canMove && Input.IsActionPressed(InputActions.Sprint));
        UpdateVelocity(canMove, delta);
        if (canMove)
        {
            HandleHotbarKeys();
            HandleMovementKeys();
        }
        if (!IsFrozen)
        {
            Hunger.Tick(delta);
            Health.Heal(Health.Max / SecondsToHeal * delta);
        }
        if (!TryClimbStep(delta))
        {
            MoveAndSlide();
        }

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

    /// <summary>Lifts the player onto a small step in front of them, such as stairs. Returns whether they were lifted.</summary>
    private bool TryClimbStep(double delta)
    {
        if (!IsOnFloor() || Velocity.Y > 0.0f)
            return false;
        // Try each axis alone: beside the wall of a staircase, only one of them leads up.
        Vector3 motion = Velocity * (float)delta;
        Vector3 up = (float)StepHeight * Vector3.Up;
        foreach (Vector3 direction in new[] { motion * Vector3.Right, motion * Vector3.Back })
        {
            bool isStep = !direction.IsZeroApprox()
                && TestMove(GlobalTransform, direction)
                && !TestMove(GlobalTransform, up)
                && !TestMove(GlobalTransform.Translated(up), direction);
            if (isStep)
            {
                Position += up + direction;
                MoveAndCollide(-up);
                return true;
            }
        }
        return false;
    }

    private void UpdateVelocity(bool canMove, double delta)
    {
        MovementInput input = new(
            canMove ? GetMoveDirection() : Vector3.Zero,
            _isSprinting,
            canMove && Input.IsActionPressed(InputActions.Jump),
            canMove ? Input.GetAxis(InputActions.FlyLower, InputActions.FlyHigher) : 0.0f);
        MovementState state = new(Velocity, IsOnFloor(), IsOnWall(), IsFlyMode, IsSwimming(), GetClimbing());
        Vector3 velocity = GetRules().GetNextVelocity(state, input, delta);
        Velocity = IsFrozen ? velocity with { Y = 0.0f } : velocity;
    }

    /// <summary>The direction that the movement keys ask for, horizontal and relative to where the camera looks.</summary>
    private Vector3 GetMoveDirection()
    {
        Vector2 input = Input.GetVector(InputActions.MoveLeft, InputActions.MoveRight, InputActions.MoveForward, InputActions.MoveBack);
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
            if (Input.IsActionJustPressed(InputActions.Hotbar[hotbarI]))
            {
                Inventory.SelectedSlot = hotbarI;
            }
        }

        if (Input.IsActionJustPressed(InputActions.HotbarNext))
        {
            Inventory.NextSelected();
        }
        else if (Input.IsActionJustPressed(InputActions.HotbarPrevious))
        {
            Inventory.PreviousSelected();
        }
    }

    private void HandleMovementKeys()
    {
        if (!IsFlyMode && Input.IsActionJustPressed(InputActions.Jump))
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
        EmitSignal(isSprinting ? SignalName.SprintStart : SignalName.SprintEnd);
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

    private void OnWorldLoaded(World _)
    {
        IsFrozen = false;
    }
}
