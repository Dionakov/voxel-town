using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>Colors the ground of the map where villagers walk a lot. Red places are the best ones for a road.</summary>
public partial class MapFootfall(Towns towns, Camera3D camera) : Control
{
    /// <summary>How many cells are colored in each town, at most.</summary>
    private const int MaxCells = 1500;
    private const double SecondsBetweenUpdates = 1.0;
    private static readonly Color Rare = new(1.0f, 0.9f, 0.2f, 0.25f);
    private static readonly Color Busy = new(1.0f, 0.1f, 0.1f, 0.8f);
    private static readonly Color Paved = new(0.3f, 0.6f, 1.0f, 0.5f);

    private readonly List<(Vector3I Cell, Color Color)> _marks = [];
    private double _secondsToUpdate;

    public override void _Ready()
    {
        SetAnchorsPreset(LayoutPreset.FullRect);
        MouseFilter = MouseFilterEnum.Ignore;
    }

    public override void _Process(double delta)
    {
        if (!IsVisibleInTree())
            return;
        _secondsToUpdate -= delta;
        if (_secondsToUpdate <= 0.0)
        {
            _secondsToUpdate = SecondsBetweenUpdates;
            _marks.Clear();
            _marks.AddRange(towns.All.SelectMany(ListMarks));
        }
        QueueRedraw();
    }

    public override void _Draw()
    {
        float blockSize = GetViewportRect().Size.Y / camera.Size;
        foreach ((Vector3I cell, Color color) in _marks)
        {
            DrawRect(new Rect2(camera.UnprojectPosition(cell), blockSize * Vector2.One), color);
        }
    }

    private static IEnumerable<(Vector3I, Color)> ListMarks(Town town)
    {
        IReadOnlyList<(Vector3I Cell, double Count)> busiest = town.Villagers.Footfall.ListBusiest(MaxCells);
        IReadOnlySet<Vector3I> paving = town.Fixtures.Find(RoadKind.Paved.BlockKey);
        double most = busiest.Where(place => !IsPaved(place.Cell)).Select(place => place.Count).DefaultIfEmpty(1.0).Max();
        return busiest.Select(place => (place.Cell, IsPaved(place.Cell) ? Paved : Rare.Lerp(Busy, (float)Math.Min(place.Count / most, 1.0))));

        bool IsPaved(Vector3I cell) => paving.Contains(cell + Vector3I.Down);
    }
}
