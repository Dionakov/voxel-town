using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>
/// Shows the way to the place on the old map and the way home, unless the player is at home. At night, it
/// also shows where the raccoons come from.
/// </summary>
public partial class WaysPanel : PanelContainer
{
    /// <summary>How often the list of places is updated. The town and the chests rarely change, so once per second is enough.</summary>
    private const double SecondsBetweenSearches = 1.0;

    private readonly OldMap _map;
    private readonly WaysHome _waysHome;
    private readonly Func<Vector3I?> _getRaccoonDen;
    private readonly Func<Vector3> _getPosition;
    private readonly Func<Vector3> _getLookDirection;
    private readonly VBoxContainer _rows = new();
    private IReadOnlyList<Place> _places = [];
    private double _secondsToSearch;

    public WaysPanel(OldMap map, WaysHome waysHome, Func<Vector3I?> getRaccoonDen, Func<Vector3> getPosition, Func<Vector3> getLookDirection)
    {
        _map = map;
        _waysHome = waysHome;
        _getRaccoonDen = getRaccoonDen;
        _getPosition = getPosition;
        _getLookDirection = getLookDirection;
        SizeFlagsHorizontal = SizeFlags.ShrinkBegin;
        MouseFilter = MouseFilterEnum.Ignore;
        SelfModulate = new Color(1.0f, 1.0f, 1.0f, 0.8f);
        AddChild(_rows);
    }

    public override void _Process(double delta)
    {
        _secondsToSearch -= delta;
        if (_secondsToSearch <= 0.0)
        {
            _secondsToSearch = SecondsBetweenSearches;
            _places = ListPlaces();
            ShowRows();
        }
        foreach ((WayRow row, Place place) in _rows.GetChildren().Cast<WayRow>().Zip(_places))
        {
            row.Update(place.Name, place.Position - _getPosition(), _getLookDirection());
        }
    }

    private IReadOnlyList<Place> ListPlaces() =>
        _getRaccoonDen() is Vector3I den ? [new Place("Raccoons", den), .. ListFarPlaces()] : ListFarPlaces();

    private IReadOnlyList<Place> ListFarPlaces()
    {
        if (_waysHome.IsAtHome(_getPosition()))
            return [];
        IReadOnlyList<Place> home = _waysHome.List(_getPosition());
        return _map.Mark is MapMark mark ? [.. home, new Place($"Old map: {mark.Name.ToLower()}", mark.Chest)] : home;
    }

    private void ShowRows()
    {
        Visible = _places.Count > 0;
        if (_rows.GetChildCount() == _places.Count)
            return;
        _rows.Clear();
        foreach (Place _ in _places)
        {
            _rows.AddChild(new WayRow());
        }
    }
}
