using System;
using System.Linq;

namespace VoxelTown;

/// <summary>Tells when every chest is full. It tells it only once, until there is enough room again.</summary>
public class ChestWatch(Chests chests)
{
    /// <summary>How many items must fit before it tells it again. A single eaten apple isn't enough.</summary>
    private const int EnoughRoom = Chest.Capacity / 10;

    public event Action? Filled;

    private bool _isFull;

    public void Tick()
    {
        int room = chests.All.Values.Sum(chest => chest.FreeSpace);
        if (_isFull)
        {
            _isFull = room < EnoughRoom;
        }
        else if (room == 0 && chests.All.Count > 0)
        {
            _isFull = true;
            Filled?.Invoke();
        }
    }
}
