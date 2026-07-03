using GameRules.Api.Models;
using GameRules.Api.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace GameRules.Api.Data;

public static class DbSeeder
{
    public static async Task SeedAsync(IServiceProvider services, IConfiguration config)
    {
        var db = services.GetRequiredService<ApplicationDbContext>();
        await db.Database.MigrateAsync();

        var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();
        foreach (var role in AppRoles.All)
        {
            if (!await roleManager.RoleExistsAsync(role))
                await roleManager.CreateAsync(new IdentityRole(role));
        }

        var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();
        var adminEmail = config["Seed:AdminEmail"];
        var adminPassword = config["Seed:AdminPassword"];

        if (!string.IsNullOrWhiteSpace(adminEmail) && !string.IsNullOrWhiteSpace(adminPassword)
            && await userManager.FindByEmailAsync(adminEmail) is null)
        {
            var admin = new ApplicationUser
            {
                UserName = adminEmail,
                Email = adminEmail,
                DisplayName = "Admin",
                EmailConfirmed = true,
            };
            var result = await userManager.CreateAsync(admin, adminPassword);
            if (result.Succeeded)
            {
                await userManager.AddToRoleAsync(admin, AppRoles.Admin);
                await userManager.AddToRoleAsync(admin, AppRoles.Editor);
            }
        }

        await SeedSampleGameAsync(db);
    }

    private static async Task SeedSampleGameAsync(ApplicationDbContext db)
    {
        if (await db.Games.AnyAsync())
            return;

        var game = new Game
        {
            Name = "The Mind",
            Slug = SlugGenerator.Generate("The Mind"),
            Description = "Speel samen kaarten in oplopende volgorde — zonder te praten.",
            MinPlayers = 2,
            MaxPlayers = 4,
            PlayTimeMinutes = 20,
            Sections = new List<Section>
            {
                new()
                {
                    Title = "Doel",
                    SortOrder = 1,
                    Body = "Speel alle kaarten van laag naar hoog op de aflegstapel. Samen winnen of samen verliezen.",
                },
                new()
                {
                    Title = "Zo speel je",
                    SortOrder = 2,
                    Items = new List<Item>
                    {
                        new() { Title = "Iedere ronde", Body = "Krijg 1 kaart per level (level 3 = 3 kaarten elk).", SortOrder = 1 },
                        new() { Title = "Leg af", Body = "Denk je de laagste kaart te hebben? Leg hem neer. Niet praten!", SortOrder = 2 },
                        new() { Title = "Fout?", Body = "Ligt er een lagere kaart nog in een hand? Je verliest een leven.", SortOrder = 3 },
                    },
                },
            },
        };

        db.Games.Add(game);
        await db.SaveChangesAsync();
    }
}
