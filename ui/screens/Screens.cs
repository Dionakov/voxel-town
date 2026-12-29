using System;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>The parent of all the screens. It hides the HUD while one of them is open.</summary>
[GlobalClass]
public partial class Screens : CanvasLayer
{
    [Export]
    public CanvasLayer Hud { get; set; } = null!;

    /// <summary>Whether the key with this action can open its screen yet.</summary>
    public Func<string, bool> IsUnlocked { get; set; } = _ => true;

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
