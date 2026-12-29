namespace VoxelTown;

/// <summary>Something that the player asked to craft.</summary>
public class CraftOrder(Recipe recipe, int times)
{
    public Recipe Recipe { get; } = recipe;

    /// <summary>How many times the recipe is still to be made.</summary>
    public int TimesLeft { get; set; } = times;
}
