namespace GameRules.Api.Models;

/// <summary>Allowed values for <see cref="Section.Type"/>.</summary>
public static class SectionTypes
{
    /// <summary>Items render as hairline-separated rows (default).</summary>
    public const string List = "list";

    /// <summary>Items render as a playing-card grid ("Kaarten" sections).</summary>
    public const string Cards = "cards";

    public static readonly string[] All = { List, Cards };

    public static string Normalize(string? value) =>
        value is not null && All.Contains(value) ? value : List;
}
