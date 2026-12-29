using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>
/// Plans a zone to dig up. The plan is a construction site that wants air in the whole zone, so builders work on it like
/// on any other site.
/// </summary>
public class DigPlan(IBlockSpace blocks, ConstructionSites sites) : IZonePlan
{
    private const int MaxLayers = 16;
    /// <summary>Builders reach the middle of a narrower pit from its edge, so it needs no steps.</summary>
    private const int MinWidthForSteps = 7;
    private static readonly Vector3I[] Sides = [Vector3I.Right, Vector3I.Left, Vector3I.Back, Vector3I.Forward, Vector3I.Up, Vector3I.Down];

    public int MinHeight => 1 - MaxLayers;
    public int MaxHeight => MaxLayers;
    public int StartHeight => 0;
    public string? Problem => null;

    /// <summary>
    /// The box between two corners. The first one decides the height: 1 is the layer above it, 2 is that layer and the one
    /// above, and so on. 0 is the layer of the corner itself, and -1 goes one block deeper.
    /// </summary>
    public BlockBox MakeBox(Vector3I first, Vector3I second, int height) => height > 0
        ? IZonePlan.MakeBox(first, second, bottom: first.Y + 1, top: first.Y + height)
        : IZonePlan.MakeBox(first, second, bottom: first.Y + height, top: first.Y);

    public string Describe(BlockBox box, int height) => $"{box.Size.X} x {box.Size.Z} blocks, {box.Size.Y} {(height > 0 ? "high" : "deep")}";

    /// <summary>
    /// Null if there is nothing to dig in the box. What people built stays, and so do resource nodes, water and the ground
    /// that holds the water back.
    /// </summary>
    public ConstructionSite? Plan(BlockBox box)
    {
        HashSet<Vector3I> steps = IsWidePit(box) ? ListSteps(box).ToHashSet() : [];
        BlockType air = BlockRegistry.GetType(BlockId.Air);
        Dictionary<Vector3I, BlockType> wanted = box.Cells
            .Where(cell => !steps.Contains(cell) && CanDig(cell))
            .ToDictionary(cell => cell - box.First, _ => air);
        return wanted.Count == 0 ? null : new ConstructionSite(box.First, new BuildingDesign("Zone to dig", ConstructionSite.DiggingKey, box.Size, 0, wanted));
    }

    private bool CanDig(Vector3I cell)
    {
        BlockType type = GetType(cell);
        bool isBuilt = type.Ground == GroundKind.None && !type.IsTreePart && !BlockRegistry.IsPlant(type.Id) && blocks.IsEdited(cell);
        return type.Id != BlockId.Air && type.Shape != BlockShape.Liquid && !type.IsFixture && !isBuilt && !BlockRegistry.IsNodePart(type.Id)
            && Sides.All(side => GetType(cell + side).Shape != BlockShape.Liquid)
            && sites.All.All(site => site.Find(cell) == null);
    }

    /// <summary>Whether the zone would be a pit that nobody can walk out of, because it has ground on every side.</summary>
    private bool IsWidePit(BlockBox box) =>
        box.Size.Y > 1 && Math.Min(box.Size.X, box.Size.Z) >= MinWidthForSteps
        && ListEdge(new BlockBox(box.First - new Vector3I(1, 0, 1), box.Last + new Vector3I(1, 0, 1))).All(cell => GetType(cell with { Y = box.First.Y }).IsSolid);

    /// <summary>The ground that stays along the edge of a pit, as steps from the top to the bottom.</summary>
    private static IEnumerable<Vector3I> ListSteps(BlockBox box) => ListEdge(box)
        .Take(box.Size.Y - 1)
        .SelectMany((cell, index) => Enumerable.Range(0, box.Size.Y - 1 - index).Select(height => cell with { Y = box.First.Y + height }));

    /// <summary>The cells along the four sides of the box, in the order of a walk around it.</summary>
    private static IEnumerable<Vector3I> ListEdge(BlockBox box)
    {
        (Vector3I first, Vector3I last) = (box.First, box.Last);
        return
        [
            .. Enumerable.Range(first.X, box.Size.X).Select(x => first with { X = x }),
            .. Enumerable.Range(first.Z + 1, box.Size.Z - 1).Select(z => new Vector3I(last.X, first.Y, z)),
            .. Enumerable.Range(1, box.Size.X - 1).Select(offset => new Vector3I(last.X - offset, first.Y, last.Z)),
            .. Enumerable.Range(1, box.Size.Z - 2).Select(offset => new Vector3I(first.X, first.Y, last.Z - offset)),
        ];
    }

    private BlockType GetType(Vector3I cell) => BlockRegistry.GetType(blocks.GetBlock(cell));
}
