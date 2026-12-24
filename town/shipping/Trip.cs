using System.Linq;

namespace VoxelTown;

/// <summary>Somebody on their way to another town and back, with goods in their hands or their cart.</summary>
/// <param name="secondsEachWay">Between the Trade Spots.</param>
public class Trip(Worker carrier, Town home, Town destination, double secondsEachWay)
{
    public Worker Carrier => carrier;
    public Town Home => home;
    public Town Destination => destination;
    public double SecondsEachWay => secondsEachWay;
    /// <summary>Before they arrive. 0 while they wait for room in the chests.</summary>
    public double SecondsLeft { get; private set; } = secondsEachWay;
    public bool IsReturning { get; private set; }
    public Town End => IsReturning ? home : destination;
    public bool HasArrived => SecondsLeft <= 0.0;

    public void Tick(double delta)
    {
        SecondsLeft = double.Max(SecondsLeft - delta, 0.0);
        carrier.Travel(Describe(), delta);
    }

    public void TurnBack()
    {
        IsReturning = true;
        SecondsLeft = secondsEachWay;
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
