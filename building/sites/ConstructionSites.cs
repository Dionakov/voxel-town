using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>What the town has decided to build. A site goes away once nothing is missing.</summary>
public class ConstructionSites(IBlockSpace blocks, ItemCatalog items)
{
    public event Action<ConstructionSite>? Added;
    /// <summary>One of its blocks changed.</summary>
    public event Action<ConstructionSite>? Changed;
    /// <summary>Finished or cancelled.</summary>
    public event Action<ConstructionSite>? Removed;
    public event Action<ConstructionSite>? Finished;

    private readonly SiteRules _rules = new(blocks);
    private readonly List<ConstructionSite> _sites = [];

    public IReadOnlyList<ConstructionSite> All => _sites;

    /// <summary>Why a design can't be built there. Null if it can.</summary>
    public string? ExplainProblem(ConstructionSite site) => _rules.ExplainProblem(site, _sites);

    public void Add(ConstructionSite site)
    {
        _sites.Add(site);
        Added?.Invoke(site);
    }

    /// <summary>What is already built stays.</summary>
    public void Cancel(ConstructionSite site)
    {
        _sites.Remove(site);
        Removed?.Invoke(site);
    }

    public void OnBlockChanged(Vector3I position)
    {
        if (_sites.Find(site => site.Find(position) != null) is not ConstructionSite changed)
            return;
        Changed?.Invoke(changed);
        if (changed.IsFinished(blocks.GetBlock))
        {
            Cancel(changed);
            Finished?.Invoke(changed);
        }
    }

    /// <summary>The items still to bring, for the parts of the sites that are loaded.</summary>
    /// <param name="isTakenCareOf">Cells to leave out, such as those somebody is already carrying a block to.</param>
    public IReadOnlyDictionary<ItemDefinition, int> CountMissing(IEnumerable<ConstructionSite> sites, Func<Vector3I, bool>? isTakenCareOf = null) => sites
        .SelectMany(site => site.Cells.Where(entry => blocks.IsLoaded(entry.Key) && site.NeedsBlock(entry.Key, blocks.GetBlock)))
        .Where(entry => !(isTakenCareOf?.Invoke(entry.Key) ?? false))
        .Select(entry => items.FindFor(entry.Value))
        .OfType<ItemDefinition>()
        .GroupBy(item => item)
        .ToDictionary(group => group.Key, group => group.Count());

    public ConstructionSitesState GetState() => new(_sites.ToList());

    /// <summary>Call before anything listens.</summary>
    public void Restore(ConstructionSitesState state) => _sites.AddRange(state.Sites);
}
