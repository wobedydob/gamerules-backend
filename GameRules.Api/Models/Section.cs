namespace GameRules.Api.Models;

/// <summary>
/// A section within a game (e.g. "Doel", "Opzet", "Kaarten").
/// May hold a freeform markdown body and/or an ordered list of items.
/// </summary>
public class Section
{
    public int Id { get; set; }

    public int GameId { get; set; }
    public Game? Game { get; set; }

    public string Title { get; set; } = string.Empty;

    /// <summary>Render mode: <see cref="SectionTypes.List"/> or <see cref="SectionTypes.Cards"/>.</summary>
    public string Type { get; set; } = SectionTypes.List;

    /// <summary>Optional freeform markdown text for the whole section.</summary>
    public string? Body { get; set; }

    public int SortOrder { get; set; }

    public List<Item> Items { get; set; } = new();
}
