using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>
/// Connects the screens and tools for designs: saving a building as a design, placing it, moving
/// a building and taking it down.
/// </summary>
public class DesignScreens
{
    /// <summary>How far away the player can aim at a building to copy it, in blocks.</summary>
    private const double AimDistance = 40.0;

    private readonly DesignPlacer _placer;
    private readonly BuildingPicker _picker;
    private readonly Action<string> _say;
    private readonly Towns _towns;

    /// <param name="world">The node that gets everything drawn between the blocks, such as the see-through copies.</param>
    public DesignScreens(
        Screens screens,
        Node hud,
        Node3D world,
        IBlockSpace blocks,
        DesignPlacer placer,
        BuildingPicker picker,
        Towns towns,
        DesignBook designs,
        Player player,
        ItemCatalog items,
        Action<string> say)
    {
        _placer = placer;
        _picker = picker;
        _say = say;
        _towns = towns;
        PlacingHint hint = new();
        DesignsScreen designsScreen = new(designs, () => towns.FindAt(WorldCoords.WorldToBlock(player.Position)), player.Inventory, items, FindBuilding, () => !picker.IsPicking);
        world.AddChild(picker);
        world.AddChild(placer);
        hud.AddChild(hint);
        screens.AddChild(designsScreen);

        designsScreen.CopyAsked += building => Pick(building, "they go into the design", "save", selection =>
        {
            BuildingDesign design = selection.MakeDesign(designs.MakeName(building.Type));
            designs.Add(design);
            say($"{design.Name} is saved. Press {KeyNames.Get("toggle_designs")} to build it again somewhere else");
        });
        designsScreen.PlaceAsked += design => placer.Start(design);
        picker.HintChanged += hint.Say;
        placer.HintChanged += hint.Say;
        placer.Started += picker.Stop;
        placer.Placed += sites => say($"{(sites.Count == 1 ? "" : $"{sites.Count} x ")}{sites[0].Design.Name} planned. Press {KeyNames.Get("toggle_designs")} to follow the work");
        towns.ForEach(town =>
        {
            world.AddChild(new SiteGhosts(town.Sites, blocks.GetBlock));
            town.Sites.Finished += site => SayFinished(town, site);
            town.SiteWatch.Stopped += (name, reason) => say($"{name} waits for you:\n{reason}");
        });

        // A road or a railway is made of many sites, so only announce the last one.
        void SayFinished(Town town, ConstructionSite site)
        {
            if (!site.IsRoad || town.Sites.All.All(other => other.Design.SpecialBlock != site.Design.SpecialBlock))
            {
                say(site.IsDemolition ? $"The {site.Design.Name.ToLower()} is taken down." : $"{site.Design.Name}: all built!");
            }
        }

        // The building where the player stands, or otherwise the one they look at.
        Building? FindBuilding()
        {
            Vector3I feet = WorldCoords.WorldToBlock(player.Position);
            return towns.FindAt(feet).Buildings.FindAround(feet) ?? (Aim() is VoxelRaycast.Hit hit ? FindBuildingOf(hit.Position) : null);
        }

        Building? FindBuildingOf(Vector3I block) =>
            new BuildingBlocks(blocks).FindBuildingOf(block, towns.FindAt(block).Buildings.ListIn(BuildingBlocks.GetRange(block)));

        VoxelRaycast.Hit? Aim() =>
            VoxelRaycast.Raycast(player.Camera.GlobalPosition, -player.Camera.GlobalBasis.Z, AimDistance, cell => BlockRegistry.GetType(blocks.GetBlock(cell)).IsSolid);
    }

    /// <summary>
    /// Lets the player choose the new place for a building. Builders only take the original
    /// down once the copy is finished.
    /// </summary>
    public void Move(Building building) => Pick(building, "they will move", "choose the new place", selection =>
        _placer.Start(selection.MakeDesign(building.Type.Name), takesDown: PlanDemolition(building, selection)));

    public void TakeDown(Building building) => Pick(building, "builders will take them away", "take it down", selection =>
    {
        _towns.FindAt(building.Position).Sites.Add(PlanDemolition(building, selection));
        _say($"Builders will take the {building.Type.Name.ToLower()} down and bring its blocks to a chest. Press {KeyNames.Get("toggle_designs")} to cancel.");
    });

    private ConstructionSite PlanDemolition(Building building, DesignSelection selection) =>
        _towns.FindAt(building.Position).Demolition.Plan(building, selection.Cells, ListNeighbors(building));

    private void Pick(Building building, string goal, string action, Action<DesignSelection> onPicked)
    {
        _placer.Stop();
        _picker.Start(building, ListNeighbors(building), new PickPurpose(goal, action, onPicked));
    }

    private IEnumerable<Building> ListNeighbors(Building building) => _towns.FindAt(building.Position).Buildings.ListNeighbors(building);
}
