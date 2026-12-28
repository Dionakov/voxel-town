using Godot;

namespace VoxelTown;

[Tool]
[GlobalClass]
public partial class ResourceNodeType : Resource
{
    private const double BaseHardness = 4.0;

    [Export]
    public StringName Kind { get; set; } = null!;
    [Export]
    public NodePurity Purity { get; set; }
    [Export]
    public Color CrystalColor { get; set; }
    [Export]
    public int RockLayer { get; set; }

    private double Multiplier()
    {
        switch (Purity)
        {
            case NodePurity.Impure:
                return 0.5;
            case NodePurity.Normal:
                return 1.0;
            case NodePurity.Pure:
                return 2.0;
        }
        GD.PrintErr("Unknown purity ", Purity);
        return 1.0;
    }

    /// <summary>The kind and the purity, to show the player.</summary>
    public string Describe() => $"{Kind.ToString().Capitalize()}, {Purity.ToString().ToLower()}";

    public double Hardness() => BaseHardness / Multiplier();
}

public enum NodePurity
{
    Impure,
    Normal,
    Pure,
}
