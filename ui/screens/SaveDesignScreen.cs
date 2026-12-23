using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>Chooses how much around a building goes into its design, such as a porch or a chimney, and saves it.</summary>
public partial class SaveDesignScreen(DesignCopier copier, DesignBook designs, BoxOutline outline, Func<Vector3> getLookDirection) : PanelScreen(new Vector2(420.0f, 0.0f), widthShare: 0.45f)
{
    /// <summary>In blocks, on each side.</summary>
    private const int MaxExtra = 8;

    public event Action<BuildingDesign>? Saved;

    private Building _building = null!;
    private BlockBox _smallest;
    private BlockBox _box;
    private (string Name, Vector3I Side)[] _sides = [];

    public void Show(Building building)
    {
        _building = building;
        _smallest = DesignCopier.GetBox(building.Room);
        _box = _smallest;
        _sides = NameSides(getLookDirection());
        outline.ShowBox(_box);
        Open();
    }

    protected override void OnClosed() => outline.Hide();

    protected override void Refresh()
    {
        DesignCopier.Copy copy = copier.CopyBox(designs.MakeName(_building.Type), _building.Type.SpecialBlock, _box);
        Title = $"Save {copy.Design.Name}";
        Content.Clear();
        Content.Row([
            Wrapped("The white box is what goes into the design. Make it bigger to take in a porch or a chimney.", Widgets.Muted),
            .. _sides.Select(side => CreateSideRow(side.Name, side.Side)),
            Wrapped($"{copy.Design.CountBlocks().Values.Sum()} blocks", Widgets.Muted),
            .. copy.LeftOut.Select(type => Wrapped($"Left out, because nobody can carry it: {type.Name}", Widgets.Bad)),
            Widgets.Button("Save", () => Save(copy.Design)),
        ]);
    }

    private Control CreateSideRow(string name, Vector3I side) => new HBoxContainer().Row(
        Widgets.Text(name).Expand(),
        Widgets.Text($"+{CountExtra(side)}"),
        Widgets.Button("-", () => Grow(side, -1)),
        Widgets.Button("+", () => Grow(side, 1)));

    private void Grow(Vector3I side, int blocks)
    {
        if (CountExtra(side) + blocks is < 0 or > MaxExtra)
            return;
        _box = _box.Grow(side, blocks);
        outline.ShowBox(_box);
        RefreshSoon();
    }

    /// <summary>How far that side is from the smallest box.</summary>
    private int CountExtra(Vector3I side)
    {
        Vector3I moved = side.X + side.Y + side.Z > 0 ? _box.Last - _smallest.Last : _box.First - _smallest.First;
        return moved.X * side.X + moved.Y * side.Y + moved.Z * side.Z;
    }

    private void Save(BuildingDesign design)
    {
        designs.Add(design);
        Close();
        Saved?.Invoke(design);
    }

    /// <summary>As the player sees them.</summary>
    private static (string Name, Vector3I Side)[] NameSides(Vector3 lookDirection)
    {
        Vector3I ahead = Mathf.Abs(lookDirection.X) > Mathf.Abs(lookDirection.Z)
            ? new Vector3I(Mathf.Sign(lookDirection.X), 0, 0)
            : new Vector3I(0, 0, lookDirection.Z > 0.0f ? 1 : -1);
        Vector3I right = new(-ahead.Z, 0, ahead.X);
        return [("In front of you", ahead), ("Behind you", -ahead), ("On your left", -right), ("On your right", right), ("Up", Vector3I.Up), ("Down", Vector3I.Down)];
    }

    private static Label Wrapped(string text, Color color)
    {
        Label label = Widgets.Text(text, color: color);
        label.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        return label;
    }
}
