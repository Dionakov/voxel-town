using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>What a save keeps about trading.</summary>
public sealed record TradeState(int Toxels, IReadOnlyDictionary<StringName, double> PriceRatios, IReadOnlyList<Person> ForHire)
{
    public Godot.Collections.Dictionary Export()
    {
        Godot.Collections.Dictionary ratios = [];
        foreach ((StringName itemId, double ratio) in PriceRatios)
        {
            ratios[itemId.ToString()] = ratio;
        }
        return new Godot.Collections.Dictionary
        {
            ["toxels"] = Toxels,
            ["price_ratios"] = ratios,
            ["for_hire"] = new Godot.Collections.Array(ForHire.Select(person => (Variant)person.Export())),
        };
    }

    public static TradeState Import(Godot.Collections.Dictionary data)
    {
        Godot.Collections.Dictionary ratios = data.GetValueOrDefault("price_ratios", new Godot.Collections.Dictionary());
        return new TradeState(
            data.GetValueOrDefault("toxels", 0),
            ratios.Keys.Where(itemId => ratios[itemId].IsNumber()).ToDictionary(itemId => new StringName(itemId.AsString()), itemId => ratios[itemId].AsDouble()),
            data.GetValueOrDefault("for_hire", new Godot.Collections.Array()).Select(Person.Import).OfType<Person>().ToList());
    }
}
