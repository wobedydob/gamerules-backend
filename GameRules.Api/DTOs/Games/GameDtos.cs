namespace GameRules.Api.DTOs.Games;

// ---- Read models ----

public record GameSummaryDto(
    int Id,
    string Name,
    string Slug,
    string? Description,
    string? ImageUrl,
    int? MinPlayers,
    int? MaxPlayers,
    int? PlayTimeMinutes);

public record GameDetailDto(
    int Id,
    string Name,
    string Slug,
    string? Description,
    string? ImageUrl,
    int? MinPlayers,
    int? MaxPlayers,
    int? PlayTimeMinutes,
    string? QuickSetup,
    string? PlayerRules,
    string? CreatedByDisplayName,
    DateTime UpdatedAt,
    IReadOnlyList<SectionDto> Sections);

public record SectionDto(
    int Id,
    string Title,
    string Type,
    string? Body,
    int SortOrder,
    IReadOnlyList<ItemDto> Items);

public record ItemDto(
    int Id,
    string Title,
    string Body,
    int SortOrder);

// ---- Write models (full replace of nested content on save) ----

public record GameWriteDto(
    string Name,
    string? Description,
    string? ImageUrl,
    int? MinPlayers,
    int? MaxPlayers,
    int? PlayTimeMinutes,
    string? QuickSetup,
    string? PlayerRules,
    List<SectionWriteDto> Sections);

public record SectionWriteDto(
    string Title,
    string? Type,
    string? Body,
    int SortOrder,
    List<ItemWriteDto> Items);

public record ItemWriteDto(
    string Title,
    string Body,
    int SortOrder);
