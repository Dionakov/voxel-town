using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>Lists every building: first those with a problem, then the workshops, then the homes.</summary>
public partial class BuildingsTab : VBoxContainer
{
    private static readonly StringName HomeBlock = "bed";

    private readonly BuildingInspector _buildings;
    private readonly RowList<(Vector3I Position, BuildingType Type), BuildingRow> _rows;
    private readonly Label _empty = Widgets.Paragraph("No building yet. A closed room with a door becomes one when you add a bed, a trade counter, a millstone...", color: Widgets.Muted);

    /// <param name="showDetails">Opens the screen of the building whose special block is at that position.</param>
    public BuildingsTab(BuildingInspector buildings, Workshops workshops, Villagers villagers, Func<Vector3> getPlayerPosition, Action<Vector3I, StringName> showDetails)
    {
        Name = "Buildings";
        _buildings = buildings;
        VBoxContainer list = new VBoxContainer().Row();
        _rows = new RowList<(Vector3I Position, BuildingType Type), BuildingRow>(
            list,
            building => new BuildingRow(building.Position, building.Type, buildings, workshops, villagers, getPlayerPosition, showDetails),
            row => row.Refresh());
        ScrollContainer scroll = Widgets.Scroll(list);
        scroll.SizeFlagsVertical = SizeFlags.ExpandFill;
        this.Row(_empty, scroll);
    }

    public void Refresh()
    {
        List<(Vector3I, BuildingType)> shown = _buildings.ListAll()
            .OrderBy(building => building.Report.IsValid)
            .ThenBy(building => building.Report.Type.SpecialBlock == HomeBlock)
            .ThenBy(building => building.Report.Type.Name)
            .Select(building => (building.Position, building.Report.Type))
            .ToList();
        _empty.Visible = shown.Count == 0;
        _rows.Show(shown);
    }
}
