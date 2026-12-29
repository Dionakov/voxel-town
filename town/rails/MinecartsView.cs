using Godot;

namespace VoxelTown;

/// <summary>Draws every minecart at its position on the rails.</summary>
public partial class MinecartsView : Node3D
{
    private readonly Town _town;
    private readonly FixtureNodes<MinecartNode> _nodes;

    public MinecartsView(Town town)
    {
        _town = town;
        _nodes = new FixtureNodes<MinecartNode>(this, Rails.MinecartKey, (_, type) => new MinecartNode(type));
        _nodes.Follow(town.Fixtures);
    }

    public override void _Process(double delta)
    {
        foreach ((Vector3I position, MinecartNode node) in _nodes.All)
        {
            if (_town.Minecarts.Find(position) is Minecart minecart)
            {
                node.Show(minecart);
            }
        }
    }
}
