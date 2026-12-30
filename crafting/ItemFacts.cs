using System.Collections.Generic;
using System.Linq;

namespace VoxelTown;

/// <summary>Describes what an item is useful for, in a few short lines built from the game's data.</summary>
public class ItemFacts(IReadOnlyList<Recipe> recipes, ItemCatalog items, Progression progression)
{
    public IEnumerable<string> List(ItemDefinition item)
    {
        if (item.Food > 0.0)
            yield return $"Food: gives back {item.Food:0} out of {Hunger.Max:0}. Hold the use button to eat it.";
        if (item.Tool is ToolStats { Kind: ToolKind.Axe } axe)
            yield return $"Breaks wood {axe.Speed:0.#} times as fast.";
        if (item.Tool is ToolStats { Kind: ToolKind.Pickaxe } pickaxe)
            yield return $"Breaks stone {pickaxe.Speed:0.#} times as fast, and mines ore.";
        if (item.Tool is ToolStats { Kind: ToolKind.Shovel } shovel)
            yield return $"Digs earth, sand and snow {shovel.Speed:0.#} times as fast.";
        if (item.Tool is { Kind: ToolKind.Hoe })
            yield return "Use it on grass or dirt to make a field.";
        if (item.Damage > 0.0)
            yield return $"Weapon: hits {item.Damage / FightStep.GetDamage(null):0.#} times as hard as a fist. Villagers take one from a chest.";
        if (item.Block is { NeedsFarmland: true })
            yield return "Plant it in a field, made with a hoe.";
        else if (item.Block is { NeedsSoil: true })
            yield return $"Plant it on grass or dirt.{(IsCrop(item) ? " In a field, villagers plant the rest." : "")}";
        if (item.Block is BlockType plant && Growth.GetSecondsToRipe(plant) is > 0.0 and var seconds)
            yield return $"Grows in {Words.FormatSeconds(seconds)}.";
        string uses = string.Join(", ", ListUses(item));
        if (uses != "")
            yield return $"Used for: {uses}.";
    }

    private static bool IsCrop(ItemDefinition item) => BlockRegistry.BlockTypes.Any(type => type.Crop == item.Id);

    /// <summary>What the item can be used for in recipes that the player has already unlocked.</summary>
    private IEnumerable<string> ListUses(ItemDefinition item) => recipes
        .Where(recipe => progression.IsUnlocked(recipe) && recipe.Ingredients.Any(ingredient => ingredient.ItemId == item.Id))
        .Select(recipe => items.Get(recipe.OutputItemId).DisplayName.ToLower())
        .Distinct();
}
