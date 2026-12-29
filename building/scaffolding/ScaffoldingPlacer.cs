using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>
/// Shows a see-through column of scaffolding while the player holds the place button. The column grows up to where they look,
/// and is placed when they let go.
/// </summary>
public partial class ScaffoldingPlacer(World world, Player player, BlockInteractor interactor) : MeshInstance3D
{
    /// <summary>Raised with a text about what the player can do. Null when the column is placed or canceled.</summary>
    public event Action<string?>? HintChanged;

    private ItemDefinition _item = null!;
    /// <summary>The lowest cell of the column. Null while the player isn't placing any.</summary>
    private Vector3I? _foot;
    private IReadOnlyList<Vector3I> _column = [];

    public void Start(Vector3I foot, ItemDefinition item)
    {
        _foot = foot;
        _item = item;
        _column = [];
        interactor.IsPaused = true;
    }

    public override void _PhysicsProcess(double delta)
    {
        if (_foot is not Vector3I foot)
            return;
        if (!player.CanAct() || Input.IsActionPressed(InputActions.BreakBlock))
        {
            Stop();
            return;
        }
        int height = Scaffolding.ChooseHeight(player.Camera.GlobalPosition, -player.Camera.GlobalBasis.Z, foot);
        Show(foot, Scaffolding.ListFree(world, foot, Math.Min(height, player.Inventory.CountOf(_item))));
        if (!Input.IsActionPressed(InputActions.PlaceBlock))
        {
            Place();
            Stop();
        }
    }

    private void Show(Vector3I foot, IReadOnlyList<Vector3I> column)
    {
        if (column.Count == _column.Count)
            return;
        _column = column;
        Mesh = GhostMesher.MeshBlocks(column.ToDictionary(cell => cell - foot, _ => _item.Block!));
        GlobalPosition = foot;
        HintChanged?.Invoke($"{column.Count} high, of {player.Inventory.CountOf(_item)} in your bag\nLook up or down: height  -  let go: place it  -  {KeyNames.Get("break_block")}: cancel");
    }

    private void Place()
    {
        foreach (Vector3I cell in _column)
        {
            world.SetBlock(cell, _item.Block!.Id);
        }
        player.Inventory.Remove(_item, _column.Count);
    }

    private void Stop()
    {
        _foot = null;
        Mesh = null;
        interactor.IsPaused = false;
        HintChanged?.Invoke(null);
    }
}
