using System.Collections.Generic;
using System.Linq;

namespace VoxelTown;

/// <summary>The Trade Spot: sells goods for Toxels, and offers people for hire.</summary>
public class Trade(PriceBook prices, PeopleMaker peopleMaker, Purse purse)
{
    public const double SecondsBetweenPeople = 5.0 * 60.0;
    public const int MaxForHire = 8;
    /// <summary>The kinds of people who come, the first of them first.</summary>
    private static readonly TraitKind[] Kinds = [TraitKind.Ordinary, TraitKind.Drawback, TraitKind.Talent];

    public int Toxels => purse.Toxels;
    public PriceBook Prices { get; } = prices;
    public IReadOnlyList<Person> ForHire => _forHire;

    private readonly List<Person> _forHire = [];
    private double _secondsToNext = SecondsBetweenPeople;

    public TradeState GetState() => new(Toxels, Prices.Ratios, _forHire.ToList());

    public void Restore(TradeState state)
    {
        purse.Restore(state.Toxels);
        Prices.Restore(state.PriceRatios);
        _forHire.Clear();
        _forHire.AddRange(state.ForHire);
    }

    /// <summary>Offers one person of each kind, for a new town.</summary>
    public void OfferFirstPeople()
    {
        foreach (TraitKind _ in Kinds)
        {
            AddPerson([]);
        }
    }

    /// <summary>Lets prices recover, and adds somebody to the people for hire from time to time, until the list is full.</summary>
    /// <param name="townNames">The names already used in the town. New people get other names.</param>
    public void Tick(double delta, IEnumerable<string> townNames)
    {
        Prices.Tick(delta);
        if (_forHire.Count >= MaxForHire)
            return;
        _secondsToNext -= delta;
        if (_secondsToNext > 0.0)
            return;
        _secondsToNext = SecondsBetweenPeople;
        AddPerson(townNames);
    }

    /// <summary>Sells items and adds the money to the player's purse. Returns what they sold for, in Toxels.</summary>
    public int Sell(ItemDefinition item, int count)
    {
        int earned = Prices.Sell(item, count);
        purse.Earn(earned);
        return earned;
    }

    public bool CanPay(int price) => purse.CanPay(price);

    /// <summary>Takes the money and removes the person from the people for hire. Check CanPay() first.</summary>
    public Person Hire(int index, int price)
    {
        purse.Pay(price);
        Person hired = _forHire[index];
        _forHire.RemoveAt(index);
        return hired;
    }

    /// <summary>Adds somebody of the kind that the list has the fewest of, so that every price stays on offer.</summary>
    private void AddPerson(IEnumerable<string> townNames)
    {
        TraitKind rarest = Kinds.MinBy(kind => _forHire.Count(person => peopleMaker.GetKind(person) == kind));
        _forHire.Add(peopleMaker.Make(rarest, townNames.Concat(_forHire.Select(person => person.Name))));
    }
}
