using System.Collections.Generic;
using System.Linq;

namespace VoxelTown;

/// <summary>The Trade Spot: sells goods for Toxels, and offers people for hire.</summary>
public class Trade(PriceBook prices, PeopleMaker peopleMaker, Purse purse)
{
    /// <summary>The list for hire has one person of each kind, so that there is always someone at the ordinary price.</summary>
    private static readonly TraitKind[] ForHireKinds = [TraitKind.Ordinary, TraitKind.Drawback, TraitKind.Talent];

    public int Toxels => purse.Toxels;
    public PriceBook Prices { get; } = prices;
    public IReadOnlyList<Person> ForHire => _forHire;

    private readonly List<Person> _forHire = [];

    public TradeState GetState() => new(Toxels, Prices.Ratios, _forHire.ToList());

    public void Restore(TradeState state)
    {
        purse.Restore(state.Toxels);
        Prices.Restore(state.PriceRatios);
        _forHire.Clear();
        _forHire.AddRange(state.ForHire.Take(ForHireKinds.Length));
    }

    /// <summary>Adds people to the list for hire until it is full.</summary>
    /// <param name="townNames">The names already used in the town. New people get other names.</param>
    public void FillForHire(IEnumerable<string> townNames)
    {
        List<string> usedNames = townNames.ToList();
        while (_forHire.Count < ForHireKinds.Length)
        {
            _forHire.Add(MakePerson(_forHire.Count, usedNames));
        }
    }

    /// <summary>Sells items and adds the money to the player's purse. Returns what they sold for, in Toxels.</summary>
    public int Sell(ItemDefinition item, int count)
    {
        int earned = Prices.Sell(item, count);
        purse.Earn(earned);
        return earned;
    }

    public bool CanPay(Trait trait) => purse.CanPay(trait.Cost);

    /// <summary>
    /// Takes the money and removes the person from the list for hire. Someone else of the same kind takes
    /// their place. Check CanPay() first.
    /// </summary>
    public Person Hire(int index, Trait trait, IEnumerable<string> townNames)
    {
        purse.Pay(trait.Cost);
        Person hired = _forHire[index];
        _forHire[index] = MakePerson(index, townNames.Append(hired.Name));
        return hired;
    }

    private Person MakePerson(int index, IEnumerable<string> townNames) =>
        peopleMaker.Make(ForHireKinds[index], townNames.Concat(_forHire.Select(person => person.Name)));
}
