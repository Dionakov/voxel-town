using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>
/// The blocks chosen for a design. It starts with the blocks that BuildingBlocks finds, and the
/// player can then add or remove some.
/// </summary>
public class DesignSelection
{
    private readonly Building _building;
    private readonly IBlockSpace _blocks;
    private readonly DesignCopier _copier;
    private readonly BlockBox _range;
    private readonly HashSet<Vector3I> _cells;

    /// <param name="others">The buildings close enough to touch this one.</param>
    public DesignSelection(Building building, IEnumerable<Building> others, IBlockSpace blocks, ItemCatalog items)
    {
        _building = building;
        _blocks = blocks;
        _copier = new DesignCopier(blocks, items);
        _range = BuildingBlocks.GetRange(building);
        ILookup<bool, Vector3I> found = new BuildingBlocks(blocks).FindConnected(building, others).ToLookup(_copier.CanCopy);
        _cells = [.. found[true]];
        LeftOut = found[false].Select(GetType).Distinct().ToList();
    }

    public IReadOnlySet<Vector3I> Cells => _cells;

    /// <summary>The types of blocks that belong to the building but can't be copied, because no item places them.</summary>
    public IReadOnlyList<BlockType> LeftOut { get; }

    public BuildingDesign MakeDesign(string name) => _copier.CopyBlocks(name, _building, _cells).Design;

    /// <summary>Adds a block to the selection or removes it. Returns why it isn't possible, or null if it worked.</summary>
    public string? Change(Vector3I cell, bool isIn)
    {
        if (ExplainProblem(cell, isIn) is string problem)
            return problem;
        SetIn(cell, isIn);
        if (PairedBlocks.FindOtherHalf(cell, GetType(cell)) is Vector3I otherHalf)
        {
            SetIn(otherHalf, isIn);
        }
        return null;
    }

    private string? ExplainProblem(Vector3I cell, bool isIn)
    {
        BlockType type = GetType(cell);
        if (!isIn)
            return cell == _building.Position ? $"{type.Name}: this is what makes it a {_building.Type.Name.ToLower()}" : null;
        if (!_range.Contains(cell))
            return "Too far from the building";
        return _copier.CanCopy(cell) ? null : $"{type.Name}: nobody can carry it, so nobody could place it again";
    }

    private void SetIn(Vector3I cell, bool isIn)
    {
        if (isIn)
        {
            _cells.Add(cell);
        }
        else
        {
            _cells.Remove(cell);
        }
    }

    private BlockType GetType(Vector3I cell) => BlockRegistry.GetType(_blocks.GetBlock(cell));
}
