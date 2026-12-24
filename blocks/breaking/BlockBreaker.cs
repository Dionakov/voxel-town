using System;
using Godot;

namespace VoxelTown;

public class BlockBreaker
{
    /// <summary>
    /// Raised with the target, the progress from 0 to 1 and the block type. The type is null when the breaking stops.
    /// </summary>
    public event Action<Vector3I, double, BlockType?>? ProgressChanged;

    private BlockType? _blockType;
    private Vector3I _target;
    private ToolStats? _tool;
    private double _elapsedSeconds;
    private double _breakSeconds;

    /// <summary>Returns true once the block is broken. Starts over when the target, its block or the tool changes.</summary>
    /// <param name="blockCount">How many blocks of that type to break at once.</param>
    public bool Update(double delta, Vector3I target, BlockType blockType, ToolStats tool, int blockCount = 1)
    {
        if (blockType != _blockType || target != _target || tool != _tool)
        {
            _blockType = blockType;
            _target = target;
            _tool = tool;
            _elapsedSeconds = 0.0;
            _breakSeconds = BreakRules.BreakSeconds(blockType, tool) * blockCount;
        }
        _elapsedSeconds += delta;
        ProgressChanged?.Invoke(_target, GetProgressRatio(), _blockType);
        return _elapsedSeconds >= _breakSeconds;
    }

    public double GetProgressRatio() => _breakSeconds <= 0.0 ? 1.0 : Mathf.Min(_elapsedSeconds / _breakSeconds, 1.0);

    /// <summary>Keeps the time past the end of the last cycle, so the rate doesn't depend on the tick length.</summary>
    public void StartNextCycle()
    {
        _elapsedSeconds = Mathf.Max(_elapsedSeconds - _breakSeconds, 0.0);
    }

    public void Reset()
    {
        if (_blockType == null)
            return;
        _blockType = null;
        _tool = null;
        _elapsedSeconds = 0.0;
        ProgressChanged?.Invoke(_target, 0.0, null);
    }
}
