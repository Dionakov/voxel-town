using System.Collections.Generic;
using System.Linq;

namespace VoxelTown;

/// <summary>The town's money, its prices, and the people for hire.</summary>
public class Trade(PriceBook prices, PeopleMaker peopleMaker)
{
    /// <summary>One of each, so there is always somebody at the ordinary price.</summary>
    private static readonly TraitKind[] ForHireKinds = [TraitKind.Ordinary, TraitKind.Drawback, TraitKind.Talent];

    public int Toxels { get; private set; }
    public PriceBook Prices { get; } = prices;
    public IReadOnlyList<Person> ForHire => _forHire;

    private readonly List<Person> _forHire = [];

    public TradeState GetState() => new(Toxels, Prices.Ratios, _forHire.ToList());

    public void Restore(TradeState state)
    {
        Toxels = state.Toxels;
        Prices.Restore(state.PriceRatios);
        _forHire.Clear();
        _forHire.AddRange(state.ForHire.Take(ForHireKinds.Length));
    }

    /// <summary>Replaces the people who were hired.</summary>
    /// <param name="townNames">People stand out better with a name of their own.</param>
    public void FillForHire(IEnumerable<string> townNames)
    {
        while (_forHire.Count < ForHireKinds.Length)
        {
            _forHire.Add(MakePerson(_forHire.Count, townNames));
        }
    }

    public void Earn(int toxels) => Toxels += toxels;

    /// <summary>Returns what they bring.</summary>
    public int Sell(ItemDefinition item, int count)
    {
        int earned = Prices.Sell(item, count);
        Earn(earned);
        return earned;
    }

    public bool CanPay(Trait trait) => Toxels >= trait.Cost;

    /// <summary>Somebody of the same kind takes the place of who leaves. Check CanPay() first.</summary>
    public Person Hire(int index, Trait trait, IEnumerable<string> townNames)
    {
        Toxels -= trait.Cost;
        Person hired = _forHire[index];
        _forHire[index] = MakePerson(index, townNames.Append(hired.Name));
        return hired;
    }

    private Person MakePerson(int index, IEnumerable<string> townNames) =>
        peopleMaker.Make(ForHireKinds[index], townNames.Concat(_forHire.Select(person => person.Name)));
}
