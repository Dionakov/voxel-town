namespace VoxelTown;

/// <summary>The names of the jobs that have no WorkTask. The other names are in WorkTask.Job.</summary>
public static class Jobs
{
    public const string None = "No job";
    /// <summary>Does whatever the town lacks most.</summary>
    public const string Any = "Helps everywhere";
    /// <summary>Works on the construction sites.</summary>
    public const string Builder = "Builder";
    /// <summary>Brings goods to other towns: see Shipments.</summary>
    public const string Carrier = "Carrier";
    /// <summary>Sells goods at the Trade Spot: see Sales.</summary>
    public const string Merchant = "Merchant";
    /// <summary>Leads a crew: see Crews.</summary>
    public const string Foreman = "Foreman";
}
