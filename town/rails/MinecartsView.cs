using Godot;

namespace VoxelTown;

/// <summary>Draws every minecart at its position on the rails.</summary>
public partial class MinecartsView : Node3D
{
    private readonly Towns _towns;
    private readonly FixtureNodes<MinecartNode> _nodes;

    public MinecartsView(Towns towns)
    {
        _towns = towns;
        _nodes = new FixtureNodes<MinecartNode>(this, Rails.MinecartKey, (_, type) => new MinecartNode(type));
        _nodes.Follow(towns.Fixtures);
    }

    public override void _Process(double delta)
    {
        foreach ((Vector3I position, MinecartNode node) in _nodes.All)
        {
            if (_towns.FindAt(position).Minecarts.Find(position) is Minecart minecart)
            {
                node.Show(minecart);
            }
        }
    }
}
