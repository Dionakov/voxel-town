namespace VoxelTown;

/// <summary>The Trade Spot, which buys goods for Toxels.</summary>
public class Trade(PriceBook prices, Purse purse)
{
    public int Toxels => purse.Toxels;
    public PriceBook Prices { get; } = prices;

    public TradeState GetState() => new(Toxels, Prices.Ratios);

    public void Restore(TradeState state)
    {
        purse.Restore(state.Toxels);
        Prices.Restore(state.PriceRatios);
    }

    /// <summary>Sells items and adds the money to the player's purse. Returns what they sold for, in Toxels.</summary>
    public int Sell(ItemDefinition item, int count)
    {
        int earned = Prices.Sell(item, count);
        purse.Earn(earned);
        return earned;
    }
}
