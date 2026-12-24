namespace VoxelTown;

/// <summary>One thing that the town needs done: filling the stock of one good, or building.</summary>
/// <param name="Id">The id of its WorkTask, or BuildingId.</param>
/// <param name="Task">Null for building, which has no WorkTask.</param>
/// <param name="Wanted">How many items the town wants: the stock goal plus what the construction sites need. For building, the number of sites.</param>
public sealed record Duty(string Id, string Name, string Job, WorkTask? Task, int Stock, int Wanted)
{
    private const string BuildingId = "building";

    public bool IsToDo => Stock < Wanted;
    /// <summary>The share of the wanted amount that is missing: 1 if there is nothing yet, 0 if there is enough.</summary>
    public double Shortage => IsToDo ? 1.0 - (double)Stock / Wanted : 0.0;

    public static Duty Build(int siteCount) => new(BuildingId, "Building", Jobs.Builder, Task: null, Stock: 0, Wanted: siteCount);
}
