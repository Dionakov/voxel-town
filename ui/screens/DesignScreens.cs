using System;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>Leads from a finished building to a saved design, and from a design to a construction site.</summary>
public class DesignScreens
{
    /// <summary>To a building to copy, in blocks.</summary>
    private const double AimDistance = 40.0;

    private readonly DesignCopier _copier;
    private readonly DesignPlacer _placer;
    private readonly Towns _towns;

    /// <param name="world">Holds what is drawn among the blocks.</param>
    public DesignScreens(Screens screens, Node hud, Node3D world, IBlockSpace blocks, DesignPlacer placer, Towns towns, DesignBook designs, Player player, ItemCatalog items, Action<string> say)
    {
        _copier = new DesignCopier(blocks, items);
        _placer = placer;
        _towns = towns;
        BoxOutline outline = new();
        PlacingHint hint = new();
        SaveDesignScreen saveScreen = new(_copier, designs, outline, () => -player.Camera.GlobalBasis.Z);
        DesignsScreen designsScreen = new(designs, () => towns.FindAt(WorldCoords.WorldToBlock(player.Position)), player.Inventory, items, FindBuilding);
        world.AddChild(outline);
        world.AddChild(placer);
        hud.AddChild(hint);
        screens.AddChild(saveScreen);
        screens.AddChild(designsScreen);

        designsScreen.CopyAsked += saveScreen.Show;
        designsScreen.PlaceAsked += design => placer.Start(design);
        saveScreen.Saved += design => say($"{design.Name} is saved. Press {KeyNames.Get("toggle_designs")} to build it again somewhere else");
        placer.HintChanged += hint.Say;
        placer.Placed += sites => say($"{(sites.Count == 1 ? "" : $"{sites.Count} x ")}{sites[0].Design.Name} planned. Press {KeyNames.Get("toggle_designs")} to follow the work");
        towns.ForEach(town =>
        {
            world.AddChild(new SiteGhosts(town.Sites, blocks.GetBlock));
            town.Sites.Finished += site => SayFinished(town, site);
        });

        // A road is made of many sites. Rails too.
        void SayFinished(Town town, ConstructionSite site)
        {
            if (!site.IsRoad || !town.Sites.All.Any(other => other.Design.SpecialBlock == site.Design.SpecialBlock))
            {
                say(site.IsDemolition ? $"The {site.Design.Name.ToLower()} is taken down." : $"{site.Design.Name}: all built!");
            }
        }

        // Where the player stands, or behind the wall they look at.
        Building? FindBuilding() =>
            FindBuildingAround(WorldCoords.WorldToBlock(player.Position))
            ?? (Aim() is VoxelRaycast.Hit wall ? FindBuildingAround(wall.Position - wall.Normal) : null);

        Building? FindBuildingAround(Vector3I inside) => towns.FindAt(inside).Buildings.FindAround(inside);

        VoxelRaycast.Hit? Aim() =>
            VoxelRaycast.Raycast(player.Camera.GlobalPosition, -player.Camera.GlobalBasis.Z, AimDistance, cell => BlockRegistry.GetType(blocks.GetBlock(cell)).IsSolid);
    }

    /// <summary>The player chooses where a copy goes. The building itself stays until the copy is ready.</summary>
    public void Move(Building building)
    {
        BuildingDesign design = _copier.CopyBox(building.Type.Name, building.Type.SpecialBlock, DesignCopier.GetBox(building.Room)).Design;
        _placer.Start(design, takesDown: _towns.FindAt(building.Position).Demolition.Plan(building));
    }
}
