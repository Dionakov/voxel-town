using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>
/// A list whose rows stay when it's refreshed: an open menu, a tooltip or a click isn't lost.
/// </summary>
/// <param name="box">Holds the rows, and nothing else.</param>
/// <param name="refresh">Puts the latest values in a row.</param>
public class RowList<TItem, TRow>(BoxContainer box, Func<TItem, TRow> create, Action<TRow> refresh)
    where TItem : notnull
    where TRow : Control
{
    private readonly Dictionary<TItem, TRow> _rows = [];

    public void Show(IEnumerable<TItem> items)
    {
        List<TItem> shown = items.ToList();
        foreach (TItem gone in _rows.Keys.Except(shown).ToList())
        {
            _rows.Remove(gone, out TRow? row);
            box.RemoveChild(row);
            row!.QueueFree();
        }
        foreach ((int index, TItem item) in shown.Index())
        {
            if (!_rows.TryGetValue(item, out TRow? row))
            {
                row = create(item);
                _rows[item] = row;
                box.AddChild(row);
            }
            box.MoveChild(row, index);
            refresh(row);
        }
    }
}
