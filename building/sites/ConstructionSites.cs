using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>The construction sites of a town. A site is removed once everything in it is built.</summary>
public class ConstructionSites(IBlockSpace blocks, ItemCatalog items)
{
    public event Action<ConstructionSite>? Added;
    /// <summary>Raised when a block inside the site changes.</summary>
    public event Action<ConstructionSite>? Changed;
    /// <summary>Raised when the site is finished or cancelled.</summary>
    public event Action<ConstructionSite>? Removed;
    public event Action<ConstructionSite>? Finished;

    private readonly SiteRules _rules = new(blocks);
    private readonly List<ConstructionSite> _sites = [];
    /// <summary>What is left to do, for the sites that have been loaded at least once.</summary>
    private readonly Dictionary<ConstructionSite, SiteTodo> _todos = [];

    public IReadOnlyList<ConstructionSite> All => _sites;

    /// <summary>Why the site can't be built there. Null if it can.</summary>
    public string? ExplainProblem(ConstructionSite site) => _rules.ExplainProblem(site, _sites);

    public void Add(ConstructionSite site)
    {
        _sites.Add(site);
        Added?.Invoke(site);
    }

    /// <summary>Removes the site. The blocks already built stay.</summary>
    public void Cancel(ConstructionSite site)
    {
        _sites.Remove(site);
        _todos.Remove(site);
        Removed?.Invoke(site);
    }

    public void OnBlockChanged(Vector3I position)
    {
        // Several sites can contain the same position. For example, a road and rails can share a bridge.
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

    /// <summary>What is left to do on the site. Null if a part of the site isn't loaded.</summary>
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

    /// <summary>Whether every chunk of the box is loaded. Testing one block for each chunk is enough.</summary>
    private bool IsLoaded(BlockBox box) => new BlockBox(WorldCoords.BlockToChunk(box.First), WorldCoords.BlockToChunk(box.Last)).Cells
        .All(chunk => blocks.IsLoaded(WorldCoords.ChunkToBlock(chunk)));

    /// <summary>
    /// How many items the loaded sites still need. Ground isn't counted, because builders don't need to bring it.
    /// </summary>
    /// <param name="isTakenCareOf">Returns true for a cell to leave out, for example because a builder is already bringing its block.</param>
    public IReadOnlyDictionary<ItemDefinition, int> CountMissing(IEnumerable<ConstructionSite> sites, Func<Vector3I, bool>? isTakenCareOf = null) => sites
        .SelectMany(site => (FindTodo(site)?.ToPlace ?? []).Where(cell => !(isTakenCareOf?.Invoke(cell) ?? false)).Select(cell => site.Find(cell)!))
        .Where(type => type.Ground == GroundKind.None)
        .CountBy(type => type)
        .Select(entry => (Item: items.FindFor(entry.Key), Count: entry.Value))
        .Where(entry => entry.Item != null)
        .GroupBy(entry => entry.Item!, entry => entry.Count)
        .ToDictionary(group => group.Key, group => group.Sum());

    public ConstructionSitesState GetState() => new(_sites.ToList());

    /// <summary>Restores the saved sites without raising Added. Call it before anything subscribes to the events.</summary>
    public void Restore(ConstructionSitesState state) => _sites.AddRange(state.Sites);
}
