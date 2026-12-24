using System.Collections.Generic;
using System.Linq;

namespace VoxelTown;

/// <summary>
/// A list of recent events, from the oldest to the newest. If an event repeats, its count
/// goes up instead of adding a line.
/// </summary>
public class Feed<T>(int maxEntries, double secondsShown) where T : notnull
{
    public sealed record Entry(T Subject, int Count, double SecondsLeft);

    public IReadOnlyList<Entry> Entries => _entries;
    /// <summary>
    /// Increases each time a line appears, disappears or changes its count, so that the screen
    /// knows when to draw the list again.
    /// </summary>
    public int Revision { get; private set; }

    private readonly List<Entry> _entries = [];

    public void Add(T subject, int count = 1)
    {
        int index = _entries.FindIndex(entry => entry.Subject.Equals(subject));
        if (index >= 0)
        {
            _entries[index] = new Entry(subject, _entries[index].Count + count, secondsShown);
        }
        else
        {
            _entries.Add(new Entry(subject, count, secondsShown));
        }
        if (_entries.Count > maxEntries)
        {
            _entries.RemoveAt(0);
        }
        Revision += 1;
    }

    public void Tick(double delta)
    {
        int before = _entries.Count;
        List<Entry> left = _entries.Select(entry => entry with { SecondsLeft = entry.SecondsLeft - delta }).Where(entry => entry.SecondsLeft > 0.0).ToList();
        _entries.Clear();
        _entries.AddRange(left);
        if (_entries.Count != before)
        {
            Revision += 1;
        }
    }
}
