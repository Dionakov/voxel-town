using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>
/// Makes seedlings, crops and picked plants grow into their next stage. It only knows the blocks that were placed
/// or changed during the game: plants made by the terrain generator don't grow.
/// </summary>
public class Growth(IBlockSpace blocks, Func<Vector3I, bool> isOccupied, SeededRandom random)
{
    /// <summary>
    /// How long to wait before trying again when a plant can't grow, because someone stands
    /// there or the chunk isn't loaded.
    /// </summary>
    private const double RetrySeconds = 5.0;

    private readonly Dictionary<Vector3I, double> _secondsLeft = [];

    /// <summary>How long a plant takes from this block to its last stage. 0 if it doesn't grow.</summary>
    public static double GetSecondsToRipe(BlockType type) =>
        type.GrowSeconds + (type.GrowsInto.IsEmpty ? 0.0 : GetSecondsToRipe(BlockRegistry.GetByKey(type.GrowsInto)));

    public GrowthState GetState() => new(_secondsLeft.ToDictionary());

    /// <summary>Restores the timers. The blocks themselves are restored with the player's changes to the world.</summary>
    public void Restore(GrowthState state)
    {
        foreach ((Vector3I cell, double seconds) in state.SecondsLeft)
        {
            _secondsLeft[cell] = seconds;
        }
    }

    public void OnBlockChanged(Vector3I cell)
    {
        BlockType type = BlockRegistry.GetType(blocks.GetBlock(cell));
        if (type.GrowSeconds > 0.0)
        {
            _secondsLeft[cell] = type.GrowSeconds;
        }
        else
        {
            _secondsLeft.Remove(cell);
        }
    }

    public void Tick(double delta)
    {
        foreach (Vector3I cell in _secondsLeft.Keys.ToList())
        {
            _secondsLeft[cell] -= delta;
            if (_secondsLeft[cell] > 0.0)
                continue;
            if (!blocks.IsLoaded(cell) || isOccupied(cell))
            {
                _secondsLeft[cell] = RetrySeconds;
                continue;
            }
            Grow(cell);
        }
    }

    private void Grow(Vector3I cell)
    {
        // If the next stage grows too, OnBlockChanged() starts a new timer for it.
        _secondsLeft.Remove(cell);
        BlockType type = BlockRegistry.GetType(blocks.GetBlock(cell));
        if (type.GrowsIntoTree != null)
        {
            GrowTree(cell, type.GrowsIntoTree);
        }
        else if (!type.GrowsInto.IsEmpty)
        {
            blocks.SetBlock(cell, BlockRegistry.GetByKey(type.GrowsInto).Id);
        }
    }

    private void GrowTree(Vector3I cell, TreeSpecies species)
    {
        int trunkHeight = random.NextInt(species.MinTrunkHeight, species.MaxTrunkHeight);
        Vector3I baseInCanvas = new(ChunkData.ChunkSize / 2, 0, ChunkData.ChunkSize / 2);
        ChunkCanvas canvas = new(new BlockId[ChunkData.DataBlockCount], ChunkData.ChunkBlockCount);
        TreePlacer.DrawTree(canvas, baseInCanvas, species, trunkHeight);
        blocks.RemoveBlock(cell);
        canvas.ToChunkData([]).Foreach((cellInCanvas, block) =>
        {
            Vector3I target = cell + cellInCanvas - baseInCanvas;
            if (block != BlockId.Air && blocks.GetBlock(target) == BlockId.Air)
            {
                blocks.SetBlock(target, block);
            }
        });
    }
}
