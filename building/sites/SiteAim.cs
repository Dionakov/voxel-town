using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>
/// Describes the construction site that the player looks at. The see-through blocks are only drawn, so this looks
/// for the first cell on the line of sight that a site still wants to fill.
/// </summary>
public class SiteAim(IBlockSpace blocks, Town town)
{
    private const double MaxDistance = 16.0;

    /// <summary>Null if there is no site in sight.</summary>
    public AimHint? Describe(Vector3 eyes, Vector3 direction)
    {
        if (town.Sites.All.Count == 0)
            return null;
        if (VoxelRaycast.Raycast(eyes, direction, MaxDistance, IsHit) is not VoxelRaycast.Hit hit)
            return null;
        return town.Sites.All.FirstOrDefault(site => IsPlanned(site, hit.Position)) is ConstructionSite found ? Describe(found) : null;

        bool IsHit(Vector3I cell) => BlockRegistry.GetType(blocks.GetBlock(cell)).IsSolid || town.Sites.All.Any(site => IsPlanned(site, cell));
    }

    private bool IsPlanned(ConstructionSite site, Vector3I cell) =>
        site.Find(cell) != null && (town.Sites.FindTodo(site)?.ToPlace.Contains(cell) ?? false);

    private AimHint Describe(ConstructionSite site)
    {
        int total = site.Design.CountBlocks().Values.Sum();
        string progress = $"{total - town.Sites.FindTodo(site)!.ToPlace.Count} of {total} blocks";
        return town.Supplies.ExplainStop(site) is string reason
            ? new AimHint(site.Design.Name, Detail: progress, Problem: $"Waits for you:\n{reason}")
            : new AimHint(site.Design.Name, Detail: DescribeWaiting(site) is string waiting ? $"{progress}\n{waiting}" : progress);
    }

    /// <summary>What the site will wait for longest. Null if everything is ready.</summary>
    private string? DescribeWaiting(ConstructionSite site) =>
        town.Supplies.List([site]).Where(supply => supply.State != SiteSupplyState.Ready).MaxBy(supply => supply.State)?.Describe();
}
