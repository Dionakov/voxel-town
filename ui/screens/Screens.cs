using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>Holds every screen, over the HUD. The HUD hides while one of them is open.</summary>
[GlobalClass]
public partial class Screens : CanvasLayer
{
    [Export]
    public CanvasLayer Hud { get; set; } = null!;

    public bool IsAnyOpen => GetChildren().OfType<GameScreen>().Any(screen => screen.Visible);

    public override void _EnterTree() => ChildEnteredTree += OnChildEnteredTree;

    private void OnChildEnteredTree(Node child)
    {
        if (child is GameScreen screen)
        {
            screen.VisibilityChanged += () => Hud.Visible = !IsAnyOpen;
        }
    }
}
