using System;
using Godot;

namespace VoxelTown;

/// <summary>Copies what people built in a zone, such as a wall or a corner of a house, to build it again elsewhere.</summary>
/// <param name="makeName">Returns the name for the copy.</param>
public class CopyPlan(DesignCopier copier, Func<string> makeName) : IZonePlan
{
    public int MinHeight => 0;
    public int MaxHeight => IZonePlan.MaxLength;
    /// <summary>The height of a wall, for a player who points at the ground.</summary>
    public int StartHeight => 3;
    public string HeightHint => "more or fewer layers";
    public bool IsCopying => true;
    public string? Problem => null;

    /// <summary>The player can point at the ground or at the blocks to copy. The height is counted from the higher corner.</summary>
    public BlockBox MakeBox(Vector3I first, Vector3I second, int height) =>
        IZonePlan.MakeBox(first, second, Math.Min(first.Y, second.Y), Math.Max(first.Y, second.Y) + height);

    public ConstructionSite? Plan(BlockBox box) => copier.CopyBox(makeName(), box) is DesignCopier.Copy copy ? new ConstructionSite(copy.Origin, copy.Design) : null;

    public string Describe(BlockBox box, int height) => $"Copy what is built here, {box.Size.X} x {box.Size.Z} blocks, {box.Size.Y} high";
}
