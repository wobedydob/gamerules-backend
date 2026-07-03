namespace GameRules.Api.Models;

public class Game
{
    public int Id { get; set; }

    /// <summary>Public game name, e.g. "1000 Bommen en Granaten".</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>URL-friendly identifier derived from the name.</summary>
    public string Slug { get; set; } = string.Empty;

    /// <summary>Short public description / tagline.</summary>
    public string? Description { get; set; }

    public string? ImageUrl { get; set; }

    public int? MinPlayers { get; set; }
    public int? MaxPlayers { get; set; }
    public int? PlayTimeMinutes { get; set; }

    /// <summary>Short "how to lay it out" markdown, shown pinned at the top.</summary>
    public string? QuickSetup { get; set; }

    /// <summary>Markdown describing how rules differ per player count.</summary>
    public string? PlayerRules { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    public string? CreatedById { get; set; }
    public ApplicationUser? CreatedBy { get; set; }

    public List<Section> Sections { get; set; } = new();
}
