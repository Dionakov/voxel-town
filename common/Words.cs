namespace VoxelTown;

/// <summary>Small rules of English, for texts that are put together.</summary>
public static class Words
{
    /// <summary>"a bed", "an oven".</summary>
    public static string WithArticle(string noun) => $"{(noun.Length > 0 && "aeiouAEIOU".Contains(noun[0]) ? "an" : "a")} {noun}";
}
