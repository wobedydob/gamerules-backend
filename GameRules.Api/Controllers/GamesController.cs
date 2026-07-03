using System.Security.Claims;
using GameRules.Api.Data;
using GameRules.Api.DTOs.Games;
using GameRules.Api.Models;
using GameRules.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace GameRules.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class GamesController : ControllerBase
{
    private readonly ApplicationDbContext _db;

    public GamesController(ApplicationDbContext db)
    {
        _db = db;
    }

    // ---- Public read endpoints ----

    [HttpGet]
    public async Task<ActionResult<IEnumerable<GameSummaryDto>>> GetAll([FromQuery] string? search)
    {
        var query = _db.Games.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(g =>
                EF.Functions.Like(g.Name, $"%{term}%") ||
                (g.Description != null && EF.Functions.Like(g.Description, $"%{term}%")));
        }

        var games = await query
            .OrderBy(g => g.Name)
            .Select(g => new GameSummaryDto(
                g.Id, g.Name, g.Slug, g.Description, g.ImageUrl,
                g.MinPlayers, g.MaxPlayers, g.PlayTimeMinutes))
            .ToListAsync();

        return Ok(games);
    }

    [HttpGet("{slug}")]
    public async Task<ActionResult<GameDetailDto>> GetBySlug(string slug)
    {
        var game = await _db.Games
            .AsNoTracking()
            .Include(g => g.CreatedBy)
            .Include(g => g.Sections.OrderBy(s => s.SortOrder))
                .ThenInclude(s => s.Items.OrderBy(i => i.SortOrder))
            .FirstOrDefaultAsync(g => g.Slug == slug);

        if (game is null)
            return NotFound();

        return Ok(ToDetailDto(game));
    }

    // ---- Authenticated write endpoints ----

    [Authorize]
    [HttpPost]
    public async Task<ActionResult<GameDetailDto>> Create(GameWriteDto dto)
    {
        var game = new Game { CreatedById = CurrentUserId() };
        ApplyWrite(game, dto);
        game.Slug = await UniqueSlugAsync(dto.Name, null);

        _db.Games.Add(game);
        await _db.SaveChangesAsync();

        var created = await LoadDetailAsync(game.Id);
        return CreatedAtAction(nameof(GetBySlug), new { slug = game.Slug }, created);
    }

    [Authorize]
    [HttpPut("{id:int}")]
    public async Task<ActionResult<GameDetailDto>> Update(int id, GameWriteDto dto)
    {
        var game = await _db.Games
            .Include(g => g.Sections)
                .ThenInclude(s => s.Items)
            .FirstOrDefaultAsync(g => g.Id == id);

        if (game is null)
            return NotFound();

        // Replace nested content wholesale (simplest editing model for the MVP).
        _db.Items.RemoveRange(game.Sections.SelectMany(s => s.Items));
        _db.Sections.RemoveRange(game.Sections);
        game.Sections.Clear();

        ApplyWrite(game, dto);
        if (!string.Equals(game.Name, dto.Name, StringComparison.Ordinal) || string.IsNullOrEmpty(game.Slug))
            game.Slug = await UniqueSlugAsync(dto.Name, game.Id);
        game.UpdatedAt = DateTime.UtcNow;

        await _db.SaveChangesAsync();
        return Ok(await LoadDetailAsync(game.Id));
    }

    [Authorize]
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        var game = await _db.Games.FindAsync(id);
        if (game is null)
            return NotFound();

        // Only the creator or an admin may delete.
        var isAdmin = User.IsInRole(AppRoles.Admin);
        if (!isAdmin && game.CreatedById != CurrentUserId())
            return Forbid();

        _db.Games.Remove(game);
        await _db.SaveChangesAsync();
        return NoContent();
    }

    // ---- Helpers ----

    private string? CurrentUserId() => User.FindFirstValue(ClaimTypes.NameIdentifier);

    private static void ApplyWrite(Game game, GameWriteDto dto)
    {
        game.Name = dto.Name.Trim();
        game.Description = dto.Description;
        game.ImageUrl = dto.ImageUrl;
        game.MinPlayers = dto.MinPlayers;
        game.MaxPlayers = dto.MaxPlayers;
        game.PlayTimeMinutes = dto.PlayTimeMinutes;
        game.QuickSetup = dto.QuickSetup;
        game.PlayerRules = dto.PlayerRules;

        game.Sections = dto.Sections
            .Select(s => new Section
            {
                Title = s.Title.Trim(),
                Type = SectionTypes.Normalize(s.Type),
                Body = s.Body,
                SortOrder = s.SortOrder,
                Items = s.Items
                    .Select(i => new Item
                    {
                        Title = i.Title.Trim(),
                        Body = i.Body,
                        SortOrder = i.SortOrder,
                    })
                    .ToList(),
            })
            .ToList();
    }

    private async Task<string> UniqueSlugAsync(string name, int? excludeId)
    {
        var baseSlug = SlugGenerator.Generate(name);
        if (string.IsNullOrEmpty(baseSlug))
            baseSlug = "game";

        var slug = baseSlug;
        var suffix = 2;
        while (await _db.Games.AnyAsync(g => g.Slug == slug && g.Id != excludeId))
        {
            slug = $"{baseSlug}-{suffix++}";
        }
        return slug;
    }

    private async Task<GameDetailDto> LoadDetailAsync(int id)
    {
        var game = await _db.Games
            .AsNoTracking()
            .Include(g => g.CreatedBy)
            .Include(g => g.Sections.OrderBy(s => s.SortOrder))
                .ThenInclude(s => s.Items.OrderBy(i => i.SortOrder))
            .FirstAsync(g => g.Id == id);
        return ToDetailDto(game);
    }

    private static GameDetailDto ToDetailDto(Game game) => new(
        game.Id, game.Name, game.Slug, game.Description, game.ImageUrl,
        game.MinPlayers, game.MaxPlayers, game.PlayTimeMinutes,
        game.QuickSetup, game.PlayerRules,
        game.CreatedBy?.DisplayName,
        game.UpdatedAt,
        game.Sections
            .OrderBy(s => s.SortOrder)
            .Select(s => new SectionDto(
                s.Id, s.Title, s.Type, s.Body, s.SortOrder,
                s.Items
                    .OrderBy(i => i.SortOrder)
                    .Select(i => new ItemDto(i.Id, i.Title, i.Body, i.SortOrder))
                    .ToList()))
            .ToList());
}
