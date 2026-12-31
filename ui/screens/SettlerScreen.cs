using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>Shows what a settler can do and which goods they want, with a button to give them the goods.</summary>
public partial class SettlerScreen(Settlers settlers, Town town, Inventory inventory, ItemCatalog items) : PanelScreen(new Vector2(420.0f, 0.0f), isAtSide: true)
{
    private const int IconSize = 32;
    private const int FaceSize = 56;

    private Villager? _villager;

    /// <summary>Chooses the settler to show. Call it before opening the screen.</summary>
    public void Choose(Villager villager) => _villager = villager;

    protected override void Refresh()
    {
        if (_villager is not Villager villager || !settlers.Met.All.Contains(villager))
        {
            Close();
            return;
        }
        Settler settler = settlers.GetSettler(villager);
        Trait trait = town.Recruiter.GetTrait(villager.Person);
        Title = villager.Person.Name;
        Content.Clear();
        Content.Row(
            new HBoxContainer().Row(
                Widgets.Icon(Wardrobe.LoadFace(villager.Person), FaceSize),
                new VBoxContainer().Row(Widgets.Heading(trait.Name), Widgets.Paragraph(trait.Description, color: Widgets.Good)).Expand()),
            Widgets.Paragraph($"\"{settler.Greeting}\""));
        if (settlers.IsHired(villager))
        {
            Content.Row(Widgets.Paragraph(town.Recruiter.FindFreeBed() == null ? "They need a free bed in the town" : "They are on their way as soon as you leave", color: Widgets.Idle));
            return;
        }
        Button give = Widgets.MainButton("Give, and invite them to the town", () =>
        {
            settlers.Hire(villager, inventory);
            RefreshSoon();
        });
        give.Disabled = !settlers.CanHire(villager, inventory);
        Content.Row([Widgets.Heading("They want"), .. settler.Wishes.Select(CreateWish), give]);
    }

    private HBoxContainer CreateWish(Ingredient wish)
    {
        ItemDefinition item = items.Get(wish.ItemId);
        int count = inventory.CountOf(item);
        return new HBoxContainer().Row(
            Widgets.Icon(item.Icon, IconSize),
            Widgets.Text(item.DisplayName).Expand(),
            Widgets.Text($"{count} / {wish.Count}", color: count >= wish.Count ? Widgets.Good : Widgets.Bad));
    }
}
