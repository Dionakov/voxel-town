using System.Globalization;

namespace VoxelTown;

/// <summary>Small rules of English grammar, for the texts that the game composes.</summary>
public static class Words
{
    /// <summary>Adds "a" or "an", as in "a bed" and "an oven".</summary>
    public static string WithArticle(string noun) => $"{(noun.Length > 0 && "aeiouAEIOU".Contains(noun[0]) ? "an" : "a")} {noun}";

    /// <summary>Writes a duration such as "30 s" or "2.5 min".</summary>
    public static string FormatSeconds(double seconds) => seconds < 60.0
        ? $"{seconds.ToString("0.#", CultureInfo.InvariantCulture)} s"
        : $"{(seconds / 60.0).ToString("0.#", CultureInfo.InvariantCulture)} min";

    /// <summary>Changes the first letter to lower case, to continue a sentence.</summary>
    public static string LowerFirst(string text) => text == "" ? "" : char.ToLowerInvariant(text[0]) + text[1..];
}
