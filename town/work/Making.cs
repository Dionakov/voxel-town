using System;
using System.Collections.Generic;

namespace VoxelTown;

/// <summary>Counts the items that villagers are making right now, so that two of them don't make the same missing piece.</summary>
public class Making
{
    private readonly Dictionary<ItemDefinition, int> _counts = [];

    public int CountOf(ItemDefinition item) => _counts.GetValueOrDefault(item);

    /// <summary>
    /// Counts the items until the result is disposed. In the steps of an errand, declare it with "using": the count
    /// then ends with the errand, even if it fails.
    /// </summary>
    public Batch Start(ItemDefinition item, int count)
    {
        Batch batch = new(this, item);
        batch.SetLeft(count);
        return batch;
    }

    public sealed class Batch(Making making, ItemDefinition item) : IDisposable
    {
        private int _left;

        /// <summary>Changes how many items of this batch are still to be made.</summary>
        public void SetLeft(int count)
        {
            making._counts[item] = making.CountOf(item) + count - _left;
            _left = count;
        }

        public void Dispose() => SetLeft(0);
    }
}
