using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>
/// Highlights the blocks that belong to a building, and lets the player add or remove some. The result is then
/// saved as a design, moved or taken down.
/// </summary>
public partial class BuildingPicker(World world, Aim aim, BlockInteractor interactor, ItemCatalog items) : Node3D
{
    /// <summary>Raised with a text about what the player can do or what is wrong. Null when the picking ends.</summary>
    public event Action<string?>? HintChanged;

    private readonly MeshInstance3D _glow = new() { Visible = false, MaterialOverride = GD.Load<Material>("res://building/designs/picked_material.tres") };
    private readonly BoxOutline _outline = new();
    private PickPurpose _purpose = null!;
    private DesignSelection? _selection;
    /// <summary>
    /// Whether dragging the mouse adds blocks or removes them, as decided by the first
    /// block. Null while the button is up.
    /// </summary>
    private bool? _isAdding;
    private Vector3I? _lastChanged;

    public bool IsPicking => _selection != null;

    public override void _Ready()
    {
        AddChild(_glow);
        AddChild(_outline);
    }

    /// <param name="neighbors">The buildings close enough to touch this one.</param>
    public void Start(Building building, IEnumerable<Building> neighbors, PickPurpose purpose)
    {
        _purpose = purpose;
        _selection = new DesignSelection(building, neighbors, world, items);
        _isAdding = null;
        interactor.IsPaused = true;
        _glow.Position = building.Position;
        _glow.Show();
        Redraw(_selection);
        Say(_selection, _selection.LeftOut.Count == 0 ? null : $"Left out, because nobody can carry it: {string.Join(", ", _selection.LeftOut.Select(type => type.Name))}");
    }

    public void Stop()
    {
        if (!IsPicking)
            return;
        _selection = null;
        _glow.Hide();
        _outline.Hide();
        interactor.IsPaused = false;
        HintChanged?.Invoke(null);
    }

    public override void _PhysicsProcess(double _delta)
    {
        if (_selection == null || !aim.CanAct())
            return;
        if (Input.IsActionJustPressed(InputActions.ToggleDesigns))
        {
            Stop();
        }
        else if (Input.IsActionJustPressed(InputActions.PlaceBlock))
        {
            Finish(_selection);
        }
        else
        {
            Point(_selection, aim.FindBlock(world));
        }
    }

    private void Finish(DesignSelection selection)
    {
        Stop();
        _purpose.OnPicked(selection);
    }

    private void Point(DesignSelection selection, Vector3I? aimed)
    {
        if (!Input.IsActionPressed(InputActions.BreakBlock))
        {
            _isAdding = null;
        }
        if (aimed is not Vector3I cell)
        {
            _outline.Hide();
            return;
        }
        _outline.ShowBox(new BlockBox(cell, cell));
        if (Input.IsActionJustPressed(InputActions.BreakBlock))
        {
            _isAdding = !selection.Cells.Contains(cell);
            _lastChanged = null;
        }
        if (_isAdding is bool isAdding && cell != _lastChanged)
        {
            _lastChanged = cell;
            string? problem = selection.Change(cell, isAdding);
            Redraw(selection);
            Say(selection, problem);
        }
    }

    private void Redraw(DesignSelection selection) =>
        _glow.Mesh = GhostMesher.MeshBlocks(selection.Cells.ToDictionary(cell => cell - (Vector3I)_glow.Position, cell => BlockRegistry.GetType(world.GetBlock(cell))));

    private void Say(DesignSelection selection, string? problem) => HintChanged?.Invoke(
        $"{problem ?? $"{selection.Cells.Count} blocks glow: {_purpose.Goal}"}\n"
        + $"{KeyNames.Get("break_block")}: leave a block out, or add one. Hold it for several\n"
        + $"{KeyNames.Get("place_block")}: {_purpose.Action}  -  {KeyNames.Get("toggle_designs")}: cancel");
}
