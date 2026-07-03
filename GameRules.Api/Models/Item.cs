namespace GameRules.Api.Models;

/// <summary>
/// A single rule/card entry inside a section, in "doe dit, krijg dat" style.
/// </summary>
public class Item
{
    public int Id { get; set; }

    public int SectionId { get; set; }
    public Section? Section { get; set; }

    public string Title { get; set; } = string.Empty;

    /// <summary>Short markdown explanation of the rule/card.</summary>
    public string Body { get; set; } = string.Empty;

    public int SortOrder { get; set; }
}
