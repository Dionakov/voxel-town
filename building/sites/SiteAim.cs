using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>
/// Describes the construction site that the player looks at. The see-through blocks are only drawn, so this looks
/// for the first cell on the line of sight that a site still wants to fill.
/// </summary>
public class SiteAim(IBlockSpace blocks, Towns towns)
{
    private const double MaxDistance = 16.0;

    /// <summary>Null if there is no site in sight.</summary>
    public AimHint? Describe(Vector3 eyes, Vector3 direction)
    {
        List<(Town Town, ConstructionSite Site)> sites = towns.All.SelectMany(town => town.Sites.All.Select(site => (town, site))).ToList();
        if (sites.Count == 0)
            return null;
        if (VoxelRaycast.Raycast(eyes, direction, MaxDistance, IsHit) is not VoxelRaycast.Hit hit)
            return null;
        (Town Town, ConstructionSite Site) found = sites.Find(entry => IsPlanned(entry, hit.Position));
        return found.Site == null ? null : Describe(found.Town, found.Site);

        bool IsHit(Vector3I cell) => BlockRegistry.GetType(blocks.GetBlock(cell)).IsSolid || sites.Exists(entry => IsPlanned(entry, cell));
    }

    private static bool IsPlanned((Town Town, ConstructionSite Site) entry, Vector3I cell) =>
        entry.Site.Find(cell) != null && (entry.Town.Sites.FindTodo(entry.Site)?.ToPlace.Contains(cell) ?? false);

    private static AimHint Describe(Town town, ConstructionSite site)
    {
        int total = site.Design.CountBlocks().Values.Sum();
        string progress = $"{total - town.Sites.FindTodo(site)!.ToPlace.Count} of {total} blocks";
        return town.Supplies.ExplainStop(site) is string reason
            ? new AimHint(site.Design.Name, Detail: progress, Problem: $"Waits for you:\n{reason}")
            : new AimHint(site.Design.Name, Detail: DescribeWaiting(town, site) is string waiting ? $"{progress}\n{waiting}" : progress);
    }

    /// <summary>What the site will wait for longest. Null if everything is ready.</summary>
    private static string? DescribeWaiting(Town town, ConstructionSite site) =>
        town.Supplies.List([site]).Where(supply => supply.State != SiteSupplyState.Ready).MaxBy(supply => supply.State)?.Describe();
}
