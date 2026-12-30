namespace VoxelTown;

/// <summary>What is close enough to a home to matter to those who live there.</summary>
/// <param name="Neighbors">How many people sleep in the other homes nearby.</param>
public sealed record Surroundings(int Neighbors, int Workstations)
{
    /// <summary>How far away people and workstations still count, in blocks.</summary>
    public const int Distance = 24;
    private const int NeighborsForCompany = 4;
    private const int WorkstationsForNoise = 3;

    public bool HasCompany => Neighbors >= NeighborsForCompany;
    public bool IsNoisy => Workstations >= WorkstationsForNoise;

    public string DescribeNeighbors() =>
        $"Neighbors: {Neighbors} within {Distance} blocks{(HasCompany ? "" : $", people like to have {NeighborsForCompany}")}";

    public string DescribeNoise() => Workstations == 0
        ? $"Noise: no workstation within {Distance} blocks"
        : $"Noise: {(Workstations == 1 ? "1 workstation" : $"{Workstations} workstations")} within {Distance} blocks{(IsNoisy ? "" : $", {WorkstationsForNoise} are too many")}";
}
