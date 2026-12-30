using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>Shows what the villagers pinned by the player are doing, and the way to each of them. It is hidden while there are none.</summary>
public partial class PinnedVillagersPanel : PanelContainer
{
    private readonly Villagers _villagers;
    private readonly Func<Vector3> _getPosition;
    private readonly Func<Vector3> _getLookDirection;
    private readonly VBoxContainer _rows = new();
    private IReadOnlyList<Villager> _pinned = [];

    public PinnedVillagersPanel(Villagers villagers, Func<Vector3> getPosition, Func<Vector3> getLookDirection)
    {
        _villagers = villagers;
        _getPosition = getPosition;
        _getLookDirection = getLookDirection;
        SizeFlagsHorizontal = SizeFlags.ShrinkBegin;
        MouseFilter = MouseFilterEnum.Ignore;
        SelfModulate = new Color(1.0f, 1.0f, 1.0f, 0.8f);
        AddChild(_rows);
    }

    public override void _Process(double delta)
    {
        List<Villager> pinned = _villagers.All.Where(villager => villager.IsPinned).ToList();
        if (!pinned.SequenceEqual(_pinned))
        {
            _pinned = pinned;
            _rows.Clear();
            _rows.Row([.. pinned.Select(villager => new PinnedVillagerRow(villager))]);
        }
        Visible = pinned.Count > 0;
        foreach (PinnedVillagerRow row in _rows.GetChildren().OfType<PinnedVillagerRow>())
        {
            row.Update(_getPosition(), _getLookDirection());
        }
    }
}
