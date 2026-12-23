using Godot;

namespace VoxelTown;

/// <summary>Shows every minecart where it is on its rails.</summary>
public partial class MinecartsView : Node3D
{
    private readonly Minecarts _minecarts;
    private readonly FixtureNodes<MinecartNode> _nodes;

    public MinecartsView(Fixtures fixtures, Minecarts minecarts)
    {
        _minecarts = minecarts;
        _nodes = new FixtureNodes<MinecartNode>(this, Rails.MinecartKey, (_, type) => new MinecartNode(type));
        _nodes.Follow(fixtures);
    }

    public override void _Process(double delta)
    {
        foreach ((Vector3I position, MinecartNode node) in _nodes.All)
        {
            if (_minecarts.Find(position) is Minecart minecart)
            {
                node.Show(minecart);
            }
        }
    }
}
