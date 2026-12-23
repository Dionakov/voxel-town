using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>A design whose materials the player is changing before it is built. The saved design stays as it is.</summary>
public class MaterialChoice(BuildingDesign original)
{
    private readonly Dictionary<BlockType, BlockType> _replacements = [];

    public BuildingDesign Original => original;

    public BuildingDesign Result => original.Swap(_replacements);

    /// <summary>What walls, floors and roofs are made of. Furniture and doors have no other version.</summary>
    public static bool IsMaterial(BlockType type) =>
        type is { IsSolid: true, Shape: BlockShape.Cube, IsFixture: false, IsBarrier: false, Ground: GroundKind.None, TreeLoot: null };

    /// <param name="material">In the original.</param>
    public BlockType GetReplacement(BlockType material) => _replacements.GetValueOrDefault(material, material);

    /// <summary>Goes to the next material that the player has.</summary>
    /// <param name="offset">-1 for the previous one.</param>
    public void Change(BlockType material, int offset, IEnumerable<BlockType> available)
    {
        List<BlockType> choices = available.Append(material).Where(IsMaterial).Distinct().OrderBy(type => type.Name).ToList();
        _replacements[material] = choices[Mathf.PosMod(choices.IndexOf(GetReplacement(material)) + offset, choices.Count)];
    }
}
