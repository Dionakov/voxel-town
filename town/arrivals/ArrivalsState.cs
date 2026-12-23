using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>What a save keeps about the groups who ask to join.</summary>
public sealed record ArrivalsState(double SecondsToNext, IReadOnlyList<Person> Group)
{
    private const string SecondsKey = "seconds_to_next";
    private const string GroupKey = "group";

    public Godot.Collections.Dictionary Export() => new()
    {
        [SecondsKey] = SecondsToNext,
        [GroupKey] = new Godot.Collections.Array(Group.Select(person => (Variant)person.Export())),
    };

    public static ArrivalsState Import(Godot.Collections.Dictionary data) => new(
        data.GetValueOrDefault(SecondsKey, Arrivals.SecondsBetweenGroups),
        data.GetValueOrDefault(GroupKey, new Godot.Collections.Array()).Select(Person.Import).OfType<Person>().ToList());
}
