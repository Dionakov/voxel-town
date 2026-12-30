using Godot;

namespace VoxelTown;

/// <summary>The sounds that one person makes when they walk and work.</summary>
public partial class BodySounds : AudioStreamPlayer3D
{
    /// <summary>How far someone walks between two steps, in blocks.</summary>
    private const double StepLength = 1.6;
    private const double SecondsBetweenHits = 0.6;
    private const float StepVolume = -16.0f;
    private const float HitVolume = -8.0f;

    private readonly IBlockSpace _blocks;
    private double _distanceToStep = StepLength;
    private double _secondsToHit;

    public BodySounds(IBlockSpace blocks)
    {
        _blocks = blocks;
        MaxDistance = 32.0f;
        UnitSize = 5.0f;
        // Lets the end of a sound ring while the next one starts.
        MaxPolyphony = 3;
    }

    /// <param name="feet">Where the person is now.</param>
    /// <param name="distance">How far they walked since the last call, in blocks.</param>
    public void Walk(Vector3 feet, double distance)
    {
        _distanceToStep -= distance;
        if (_distanceToStep > 0.0)
            return;
        _distanceToStep = StepLength;
        // Half a block down, to also find low blocks such as a rug.
        BlockType ground = GetBlockType(WorldCoords.WorldToBlock(feet + 0.5f * Vector3.Down));
        PlaySound(BlockSounds.GetStep(ground), StepVolume);
    }

    /// <summary>Call it at every tick while the person works at that block.</summary>
    public void Work(Vector3I block, double delta)
    {
        _secondsToHit -= delta;
        if (_secondsToHit > 0.0)
            return;
        _secondsToHit = SecondsBetweenHits;
        PlaySound(BlockSounds.GetHit(GetBlockType(block)), HitVolume);
    }

    public void PlaySound(AudioStream sound, float volume)
    {
        // A new stream stops the sounds that still ring, so only change it if it is a different one.
        if (Stream != sound)
        {
            Stream = sound;
        }
        VolumeDb = volume;
        Play();
    }

    private BlockType GetBlockType(Vector3I position) => BlockRegistry.GetType(_blocks.GetBlock(position));
}
