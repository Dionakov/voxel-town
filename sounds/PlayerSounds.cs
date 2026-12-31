using Godot;

namespace VoxelTown;

/// <summary>Plays the player's steps, and the sounds of the blocks that they break, use, place and collect.</summary>
public partial class PlayerSounds : Node3D
{
    private const float PlaceVolume = -10.0f;
    private const float UseVolume = 0.0f;
    private const float CollectVolume = -16.0f;
    private static readonly AudioStream PlaceSound = GD.Load<AudioStream>("res://sounds/place.tres");
    private static readonly AudioStream CollectSound = GD.Load<AudioStream>("res://sounds/collect.tres");

    private readonly Player _player;
    private readonly BodySounds _body;
    /// <summary>Separate from the body, because the last hit on a block still rings when its items come.</summary>
    private readonly BodySounds _hands;
    private Vector3 _position;

    public PlayerSounds(Player player, BlockInteractor blockInteractor, IBlockSpace blocks)
    {
        _player = player;
        _body = new BodySounds(blocks);
        _hands = new BodySounds(blocks);
        AddChild(_body);
        AddChild(_hands);
        blockInteractor.BreakProgressChanged += (position, _, blockType) =>
        {
            // The type is null when the player stops.
            if (blockType != null)
            {
                _body.Work(position, GetPhysicsProcessDeltaTime());
            }
        };
        blockInteractor.BlockUsed += (_, type) =>
        {
            if (type.UseSound != null)
            {
                _hands.PlaySound(type.UseSound, UseVolume);
            }
        };
        blockInteractor.Placed += _ => _hands.PlaySound(PlaceSound, PlaceVolume);
        blockInteractor.Collected += (_, _, _) => _hands.PlaySound(CollectSound, CollectVolume);
    }

    public override void _PhysicsProcess(double delta)
    {
        Vector3 move = _player.Position - _position;
        _position = _player.Position;
        Position = _position;
        if (_player.IsOnFloor())
        {
            _body.Walk(_position, (move with { Y = 0.0f }).Length());
        }
    }
}
