using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>Draws the blocks that are still missing on every construction site.</summary>
public partial class SiteGhosts(ConstructionSites sites, Func<Vector3I, BlockId> getBlock) : Node3D
{
    /// <summary>
    /// The shortest time between two updates of the drawing. Several builders can change several blocks in a second,
    /// and one update is enough for all of them.
    /// </summary>
    private const double SecondsBetweenRedraws = 0.25;

    private readonly Dictionary<ConstructionSite, MeshInstance3D> _ghosts = [];
    private readonly HashSet<ConstructionSite> _toRedraw = [];
    private double _secondsToRedraw;

    public override void _Ready()
    {
        foreach (ConstructionSite site in sites.All)
        {
            Add(site);
        }
        sites.Added += Add;
        sites.Changed += site => _toRedraw.Add(site);
        sites.Removed += Remove;
    }

    public override void _Process(double delta)
    {
        _secondsToRedraw -= delta;
        if (_secondsToRedraw > 0.0 || _toRedraw.Count == 0)
            return;
        _secondsToRedraw = SecondsBetweenRedraws;
        foreach (ConstructionSite site in _toRedraw)
        {
            _ghosts[site].Mesh = GhostMesher.MeshBlocks(ListMissing(site));
        }
        _toRedraw.Clear();
    }

    private Dictionary<Vector3I, BlockType> ListMissing(ConstructionSite site) => site.Design.Blocks
        .Where(entry => getBlock(site.Origin + entry.Key) != entry.Value.Id)
        .ToDictionary(entry => entry.Key, entry => entry.Value);

    private void Add(ConstructionSite site)
    {
        MeshInstance3D ghost = new() { Position = site.Origin };
        _ghosts[site] = ghost;
        AddChild(ghost);
        if (site.IsDigging)
        {
            ZoneBox box = new(showsThroughGround: false);
            ghost.AddChild(box);
            box.ShowBox(new BlockBox(Vector3I.Zero, site.Design.Size - Vector3I.One));
        }
        _toRedraw.Add(site);
    }

    private void Remove(ConstructionSite site)
    {
        _toRedraw.Remove(site);
        if (_ghosts.Remove(site, out MeshInstance3D? ghost))
        {
            ghost.QueueFree();
        }
    }
}
