using System.Linq;

namespace VoxelTown;

/// <summary>Somebody on their way to another town and back, with goods in their hands or their cart.</summary>
/// <param name="route">From home to the destination.</param>
public class Trip(Worker carrier, Town home, Town destination, TradeRoute route)
{
    public Worker Carrier => carrier;
    public Town Home => home;
    public Town Destination => destination;
    /// <summary>Before they arrive. 0 while they wait for room in the chests.</summary>
    public double SecondsLeft { get; private set; } = route.Seconds;
    public bool IsReturning { get; private set; }
    public Town End => IsReturning ? home : destination;
    public bool HasArrived => SecondsLeft <= 0.0;

    public void Tick(double delta)
    {
        SecondsLeft = double.Max(SecondsLeft - delta, 0.0);
        carrier.Travel(Describe(), HasArrived ? null : route.FindOnRoad(IsReturning ? SecondsLeft : route.Seconds - SecondsLeft), delta);
    }

    public void TurnBack()
    {
        IsReturning = true;
        SecondsLeft = route.Seconds;
    }

    /// <summary>For somebody from a save.</summary>
    public void Continue(double secondsLeft, bool isReturning)
    {
        IsReturning = isReturning;
        SecondsLeft = secondsLeft;
    }

    private string Describe()
    {
        if (HasArrived)
            return $"Waiting for room in the chests of the {End.Name.ToLower()}";
        string goods = string.Join(", ", carrier.Load.Counts.Select(entry => $"{entry.Key.DisplayName.ToLower()} ×{entry.Value}"));
        return goods == "" ? $"On the way to the {End.Name.ToLower()}" : $"Bringing {goods} to the {End.Name.ToLower()}";
    }
}
