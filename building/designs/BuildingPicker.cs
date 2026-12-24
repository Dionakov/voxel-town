using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>Makes the blocks of a building glow, and lets the player correct them by pointing, before they are saved as a design.</summary>
public partial class BuildingPicker(World world, Aim aim, BlockInteractor interactor, Towns towns, DesignBook designs, ItemCatalog items) : Node3D
{
    /// <summary>What the player can do now, or what is wrong. Null at the end.</summary>
    public event Action<string?>? HintChanged;
    public event Action<BuildingDesign>? Saved;

    private readonly MeshInstance3D _glow = new() { Visible = false, MaterialOverride = GD.Load<Material>("res://building/designs/picked_material.tres") };
    private readonly BoxOutline _outline = new();
    private Building? _building;
    private DesignSelection? _selection;
    /// <summary>What dragging does: the same as to the first block. Null while the button is up.</summary>
    private bool? _isAdding;
    private Vector3I? _lastChanged;

    public bool IsPicking => _selection != null;

    public override void _Ready()
    {
        AddChild(_glow);
        AddChild(_outline);
    }

    public void Start(Building building)
    {
        IEnumerable<Building> others = towns.All.SelectMany(town => town.Buildings.ListIn(BuildingBlocks.GetRange(building)));
        _building = building;
        _selection = new DesignSelection(building, others, world, items);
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
            Save(_selection);
        }
        else
        {
            Point(_selection, aim.FindBlock(world));
        }
    }

    private void Save(DesignSelection selection)
    {
        BuildingDesign design = selection.MakeDesign(designs.MakeName(_building!.Type));
        designs.Add(design);
        Stop();
        Saved?.Invoke(design);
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
        _glow.Mesh = GhostMesher.MeshBlocks(selection.Cells.ToDictionary(cell => cell - _building!.Position, cell => BlockRegistry.GetType(world.GetBlock(cell))));

    private void Say(DesignSelection selection, string? problem) => HintChanged?.Invoke(
        $"{problem ?? $"{selection.Cells.Count} blocks glow: they go into the design"}\n"
        + $"{KeyNames.Get("break_block")}: leave a block out, or add one. Hold it for several\n"
        + $"{KeyNames.Get("place_block")}: save  -  {KeyNames.Get("toggle_designs")}: cancel");
}
