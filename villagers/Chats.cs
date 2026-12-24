using System.Collections.Generic;
using System.Linq;

namespace VoxelTown;

/// <summary>
/// Makes idle villagers who stand near each other talk for a moment. It is only an
/// animation, with no effect on the town.
/// </summary>
public class Chats(SeededRandom random)
{
    /// <summary>Villagers farther apart than this don't start to talk, in blocks.</summary>
    private const float MaxDistance = 3.5f;
    /// <summary>Villagers closer than this don't start to talk, because their bodies would overlap.</summary>
    private const float MinDistance = 1.4f;
    private const float MinSeconds = 6.0f;
    private const float MaxSeconds = 15.0f;
    /// <summary>How long villagers wait after a chat before they start another one.</summary>
    private const double SecondsBetweenChats = 20.0;
    private const double SecondsBetweenSearches = 1.0;
    private const double SecondsPerTurn = 2.5;

    private readonly List<Chat> _chats = [];
    /// <summary>The time from which each villager can talk again, compared with _now.</summary>
    private readonly Dictionary<Villager, double> _nextChats = [];
    private double _now;
    private double _nextSearch;

    public void Tick(IReadOnlyList<Villager> villagers, double delta)
    {
        _now += delta;
        foreach (Chat chat in _chats.Where(chat => _now >= chat.End || !chat.First.IsFree || !chat.Second.IsFree).ToList())
        {
            End(chat);
        }
        foreach (Chat chat in _chats)
        {
            bool isFirstSpeaking = (int)((chat.End - _now) / SecondsPerTurn) % 2 == 0;
            chat.First.TalkWith(chat.Second, isFirstSpeaking);
            chat.Second.TalkWith(chat.First, !isFirstSpeaking);
        }
        if (_now >= _nextSearch)
        {
            _nextSearch = _now + SecondsBetweenSearches;
            StartChats(villagers.Where(CanStart).ToList());
        }
    }

    /// <summary>Ends the villager's chat. Call it before the villager is removed from the town.</summary>
    public void Forget(Villager villager)
    {
        foreach (Chat chat in _chats.Where(chat => chat.First == villager || chat.Second == villager).ToList())
        {
            End(chat);
        }
        _nextChats.Remove(villager);
    }

    private bool CanStart(Villager villager) =>
        villager.IsFree && villager.Companion == null && _now >= _nextChats.GetValueOrDefault(villager);

    private void StartChats(List<Villager> free)
    {
        while (free.Count > 1)
        {
            Villager first = free[^1];
            free.RemoveAt(free.Count - 1);
            if (free.Find(other => other.Position.DistanceTo(first.Position) is >= MinDistance and <= MaxDistance) is not Villager second)
                continue;
            free.Remove(second);
            _chats.Add(new Chat(first, second, _now + random.NextFloat(MinSeconds, MaxSeconds)));
        }
    }

    private void End(Chat chat)
    {
        _chats.Remove(chat);
        foreach (Villager villager in new[] { chat.First, chat.Second })
        {
            villager.StopTalking();
            _nextChats[villager] = _now + SecondsBetweenChats;
        }
    }

    private sealed record Chat(Villager First, Villager Second, double End);
}
