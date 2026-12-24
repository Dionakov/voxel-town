namespace VoxelTown;

/// <summary>Something the town can have its people do: fill the stock of one good, or build.</summary>
/// <param name="Id">The id of its task, or BuildingId.</param>
/// <param name="Task">Null for building.</param>
/// <param name="Wanted">The stock goal and what the construction sites wait for. For building, the number of sites.</param>
public sealed record Duty(string Id, string Name, string Job, WorkTask? Task, int Stock, int Wanted)
{
    public const string BuildingId = "building";

    public bool IsToDo => Stock < Wanted;
    /// <summary>Which part isn't there: 1 for all of it, 0 when there's enough.</summary>
    public double Shortage => IsToDo ? 1.0 - (double)Stock / Wanted : 0.0;

    public static Duty Build(int siteCount) => new(BuildingId, "Building", Jobs.Builder, Task: null, Stock: 0, Wanted: siteCount);
}
