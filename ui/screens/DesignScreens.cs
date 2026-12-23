using System;
using Godot;

namespace VoxelTown;

/// <summary>Leads from a finished building to a saved design, and from a design to a construction site.</summary>
public class DesignScreens
{
    /// <summary>To a building to copy, in blocks.</summary>
    private const double AimDistance = 40.0;

    /// <param name="world">Holds what is drawn among the blocks.</param>
    public DesignScreens(Screens screens, Node hud, Node3D world, IBlockSpace blocks, DesignPlacer placer, Town town, DesignBook designs, Villagers villagers, Player player, ItemCatalog items, Action<string> say)
    {
        BoxOutline outline = new();
        PlacingHint hint = new();
        SaveDesignScreen saveScreen = new(new DesignCopier(blocks, items), designs, outline, () => -player.Camera.GlobalBasis.Z);
        DesignsScreen designsScreen = new(designs, town, villagers, player.Inventory, items, FindBuilding);
        world.AddChild(outline);
        world.AddChild(new SiteGhosts(town.Sites, blocks.GetBlock));
        world.AddChild(placer);
        hud.AddChild(hint);
        screens.AddChild(saveScreen);
        screens.AddChild(designsScreen);

        designsScreen.CopyAsked += saveScreen.Show;
        designsScreen.PlaceAsked += placer.Start;
        saveScreen.Saved += design => say($"{design.Name} is saved. Press {KeyNames.Get("toggle_designs")} to build it again somewhere else");
        placer.HintChanged += hint.Say;
        placer.Placed += site => say($"{site.Design.Name} is planned. Press {KeyNames.Get("toggle_designs")} to follow it");
        town.Sites.Finished += site => say($"{site.Design.Name} is built!");

        // Where the player stands, or behind the wall they look at.
        Building? FindBuilding() =>
            town.Buildings.FindAround(WorldCoords.WorldToBlock(player.Position))
            ?? (Aim() is VoxelRaycast.Hit wall ? town.Buildings.FindAround(wall.Position - wall.Normal) : null);

        VoxelRaycast.Hit? Aim() =>
            VoxelRaycast.Raycast(player.Camera.GlobalPosition, -player.Camera.GlobalBasis.Z, AimDistance, cell => BlockRegistry.GetType(blocks.GetBlock(cell)).IsSolid);
    }
}
