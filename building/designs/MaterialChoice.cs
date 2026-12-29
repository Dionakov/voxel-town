using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>A design whose materials the player is replacing before it is built. The saved design doesn't change.</summary>
public class MaterialChoice(BuildingDesign original)
{
    private readonly Dictionary<BlockType, BlockType> _replacements = [];

    /// <summary>The saved design. The replaced materials stay when it gets another name or category.</summary>
    public BuildingDesign Original { get; set; } = original;

    public BuildingDesign Result => Original.Swap(_replacements);

    /// <summary>
    /// Whether the player can replace this block by another material. It is the case for walls, floors and roofs,
    /// but not for furniture and doors.
    /// </summary>
    public static bool IsMaterial(BlockType type) =>
        type is { IsSolid: true, Shape: BlockShape.Cube, IsFixture: false, IsBarrier: false, Ground: GroundKind.None, TreeLoot: null };

    /// <param name="material">The block type in the original design.</param>
    public BlockType GetReplacement(BlockType material) => _replacements.GetValueOrDefault(material, material);

    /// <summary>Replaces a material by the next one in the list of available ones.</summary>
    /// <param name="offset">1 for the next material, -1 for the previous one.</param>
    public void Change(BlockType material, int offset, IEnumerable<BlockType> available)
    {
        List<BlockType> choices = available.Append(material).Where(IsMaterial).Distinct().OrderBy(type => type.Name).ToList();
        _replacements[material] = choices[Mathf.PosMod(choices.IndexOf(GetReplacement(material)) + offset, choices.Count)];
    }
}
