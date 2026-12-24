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
    /// <summary>For the sites that have been loaded.</summary>
    private readonly Dictionary<ConstructionSite, SiteTodo> _todos = [];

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
        _todos.Remove(site);
        Removed?.Invoke(site);
    }

    public void OnBlockChanged(Vector3I position)
    {
        // A road and rails can share a bridge.
        foreach (ConstructionSite site in _sites.FindAll(site => site.Find(position) != null))
        {
            OnBlockChanged(site, position);
        }
    }

    private void OnBlockChanged(ConstructionSite changed, Vector3I position)
    {
        _todos.GetValueOrDefault(changed)?.OnBlockChanged(position);
        Changed?.Invoke(changed);
        if (changed.IsFinished(blocks.GetBlock))
        {
            Cancel(changed);
            Finished?.Invoke(changed);
            if (changed.TakesDown is ConstructionSite demolition)
            {
                Add(demolition);
            }
        }
    }

    /// <summary>What is left to do there. Null when a part of it isn't loaded.</summary>
    public SiteTodo? FindTodo(ConstructionSite site)
    {
        if (!IsLoaded(site.Box))
            return null;
        if (!_todos.TryGetValue(site, out SiteTodo? todo))
        {
            todo = new SiteTodo(site, blocks.GetBlock);
            _todos[site] = todo;
        }
        return todo;
    }

    /// <summary>One block per chunk is enough to know.</summary>
    private bool IsLoaded(BlockBox box) => new BlockBox(WorldCoords.BlockToChunk(box.First), WorldCoords.BlockToChunk(box.Last)).Cells
        .All(chunk => blocks.IsLoaded(WorldCoords.ChunkToBlock(chunk)));

    /// <summary>The items still to bring, for the sites that are loaded. Ground is everywhere: nobody has to bring it.</summary>
    /// <param name="isTakenCareOf">Cells to leave out, such as those somebody is already carrying a block to.</param>
    public IReadOnlyDictionary<ItemDefinition, int> CountMissing(IEnumerable<ConstructionSite> sites, Func<Vector3I, bool>? isTakenCareOf = null) => sites
        .SelectMany(site => (FindTodo(site)?.ToPlace ?? []).Where(cell => !(isTakenCareOf?.Invoke(cell) ?? false)).Select(cell => site.Find(cell)!))
        .Where(type => type.Ground == GroundKind.None)
        .CountBy(type => type)
        .Select(entry => (Item: items.FindFor(entry.Key), Count: entry.Value))
        .Where(entry => entry.Item != null)
        .GroupBy(entry => entry.Item!, entry => entry.Count)
        .ToDictionary(group => group.Key, group => group.Sum());

    public ConstructionSitesState GetState() => new(_sites.ToList());

    /// <summary>Call before anything listens.</summary>
    public void Restore(ConstructionSitesState state) => _sites.AddRange(state.Sites);
}
