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

        await BackfillCardSectionTypesAsync(db);
        await SeedSampleGamesAsync(db);
        await BackfillSetupAsync(db);
    }

    /// <summary>Fill QuickSetup/PlayerRules on pre-existing sample games that lack them (never overwrites edits).</summary>
    private static async Task BackfillSetupAsync(ApplicationDbContext db)
    {
        var samples = SampleGames().ToDictionary(g => g.Slug);
        var existing = await db.Games
            .Where(g => g.QuickSetup == null && g.PlayerRules == null)
            .ToListAsync();

        var changed = false;
        foreach (var game in existing)
        {
            if (!samples.TryGetValue(game.Slug, out var sample))
                continue;
            if (sample.QuickSetup is null && sample.PlayerRules is null)
                continue;
            game.QuickSetup = sample.QuickSetup;
            game.PlayerRules = sample.PlayerRules;
            changed = true;
        }

        if (changed)
            await db.SaveChangesAsync();
    }

    /// <summary>Existing "Kaarten" sections predate the Type column — set them to cards.</summary>
    private static async Task BackfillCardSectionTypesAsync(ApplicationDbContext db)
    {
        var kaartSections = await db.Sections
            .Where(s => s.Type == SectionTypes.List && s.Title.Contains("aart"))
            .ToListAsync();
        if (kaartSections.Count == 0)
            return;

        foreach (var s in kaartSections)
            s.Type = SectionTypes.Cards;
        await db.SaveChangesAsync();
    }

    /// <summary>Adds each sample game only if its slug is not present (idempotent).</summary>
    private static async Task SeedSampleGamesAsync(ApplicationDbContext db)
    {
        var existingSlugs = (await db.Games.Select(g => g.Slug).ToListAsync()).ToHashSet();

        var toAdd = SampleGames().Where(g => !existingSlugs.Contains(g.Slug)).ToList();
        if (toAdd.Count == 0)
            return;

        db.Games.AddRange(toAdd);
        await db.SaveChangesAsync();
    }

    private static List<Game> SampleGames()
    {
        Game G(string name, string desc, int min, int max, int time, List<Section> sections,
            string? quickSetup = null, string? playerRules = null)
        {
            foreach (var s in sections)
                s.Type = SectionTypes.Normalize(s.Type);
            return new Game
            {
                Name = name,
                Slug = SlugGenerator.Generate(name),
                Description = desc,
                MinPlayers = min,
                MaxPlayers = max,
                PlayTimeMinutes = time,
                QuickSetup = quickSetup,
                PlayerRules = playerRules,
                Sections = sections,
            };
        }

        Section List(string title, int order, string? body = null, params Item[] items) =>
            new()
            {
                Title = title,
                Type = SectionTypes.List,
                SortOrder = order,
                Body = body,
                Items = items.ToList(),
            };

        Section Cards(string title, int order, params Item[] items) =>
            new()
            {
                Title = title,
                Type = SectionTypes.Cards,
                SortOrder = order,
                Items = items.ToList(),
            };

        Item I(string title, string body, int order) =>
            new() { Title = title, Body = body, SortOrder = order };

        return new List<Game>
        {
            G("The Mind", "Speel samen kaarten in oplopende volgorde — zonder te praten.", 2, 4, 20,
                new List<Section>
                {
                    List("Doel", 1,
                        "Speel alle kaarten van laag naar hoog op de aflegstapel. Samen winnen of samen verliezen."),
                    List("Zo speel je", 2, null,
                        I("Iedere ronde", "Krijg 1 kaart per level (level 3 = 3 kaarten elk).", 1),
                        I("Leg af", "Denk je de laagste kaart te hebben? Leg hem neer. Niet praten!", 2),
                        I("Fout?", "Ligt er nog een lagere kaart in een hand? Je verliest samen een leven.", 3)),
                    List("Einde", 3,
                        "Levens op = ronde verloren. Haal je het laatste level? Gewonnen!"),
                },
                quickSetup: "Leg de levens en werpsterren in het midden. Schud de 100 getalkaarten tot één stapel. Iedereen begint met lege handen.",
                playerRules: "- **2 spelers:** 12 levels\n- **3 spelers:** 10 levels\n- **4 spelers:** 8 levels\n\nStart met **1 leven per speler** en samen **1 werpster**."),

            G("Bever Bende", "Geheugen-kaartspel: zorg dat jouw kaarten zo weinig mogelijk waard zijn.", 2, 6, 20,
                new List<Section>
                {
                    List("Doel", 1,
                        "Verzamel zo min mogelijk strafpunten. Wie na alle rondes het laagst staat, wint."),
                    List("Opzet", 2, null,
                        I("Kaarten", "Ieder krijgt 4 kaarten, gedekt in een rij voor zich.", 1),
                        I("Spieken", "Je mag je 2 buitenste kaarten aan het begin één keer bekijken.", 2)),
                    List("Je beurt", 3, null,
                        I("Trek een kaart", "Pak de bovenste van de trek- of aflegstapel.", 1),
                        I("Ruil of leg af", "Ruil de kaart met één van je eigen kaarten, of leg hem meteen af.", 2),
                        I("Actie?", "Legt je afgelegde kaart een actie bloot? Voer die direct uit.", 3)),
                    Cards("Actiekaarten", 4,
                        I("Kijker", "Speel af → bekijk 1 van je eigen kaarten.", 1),
                        I("Gluurder", "Speel af → bekijk 1 kaart van een tegenstander.", 2),
                        I("Ruiler", "Speel af → verwissel 2 kaarten (van jou en/of anderen), zonder te kijken.", 3),
                        I("Beverkoning", "De hoogste kaart. Zie dat je 'm kwijtraakt!", 4)),
                    List("Einde van de ronde", 5,
                        "Roep aan het begin van je beurt \"stop\". Iedereen legt open; tel de waarden bij elkaar op."),
                },
                quickSetup: "Schud de kaarten. Geef ieder 4 kaarten, gedekt in een 2×2 voor zich. De rest is de trekstapel; draai de bovenste kaart om als aflegstapel."),

            G("Sushi Go!", "Snel kaartspel: pak de lekkerste combinaties sushi van de lopende band.", 2, 5, 15,
                new List<Section>
                {
                    List("Doel", 1,
                        "Verzamel over 3 rondes de meeste punten met slimme sushi-combinaties."),
                    List("Zo speel je", 2, null,
                        I("Kies & geef door", "Kies tegelijk 1 kaart uit je hand, leg 'm open en geef de rest door naar links.", 1),
                        I("Herhaal", "Zo raakt de hand op. Tel dan de ronde en deel opnieuw.", 2)),
                    Cards("Kaarten", 3,
                        I("Maki-rol", "Meeste rolletjes → 6 punten, op één na meeste → 3.", 1),
                        I("Tempura", "Per 2 tempura → 5 punten. Eén losse telt niet.", 2),
                        I("Sashimi", "Per 3 sashimi → 10 punten.", 3),
                        I("Dumpling", "Hoe meer, hoe beter: 1 / 3 / 6 / 10 / 15 punten.", 4),
                        I("Nigiri", "Ei = 1, zalm = 2, inktvis = 3 punten.", 5),
                        I("Wasabi", "Verdrievoudigt de eerstvolgende nigiri die je speelt.", 6),
                        I("Eetstokjes", "Ruil later in een beurt 2 kaarten tegelijk uit je hand.", 7),
                        I("Pudding", "Aan het eind: meeste → +6, minste → −6.", 8)),
                    List("Einde", 4,
                        "Na 3 rondes tel je de puddingen mee. Meeste punten wint."),
                },
                quickSetup: "Schud de kaarten en deel ieder een hand (zie hieronder). De rest is de trekstapel. Leg pen en papier klaar voor de punten.",
                playerRules: "Kaarten per speler in de hand:\n\n- **2 spelers:** 10 kaarten\n- **3 spelers:** 9 kaarten\n- **4 spelers:** 8 kaarten\n- **5 spelers:** 7 kaarten"),

            G("Qwixx", "Dobbelspel: kruis slim getallen aan zonder vast te lopen.", 2, 5, 15,
                new List<Section>
                {
                    List("Doel", 1,
                        "Kruis zoveel mogelijk getallen aan in vier kleurrijen. Meeste punten wint."),
                    List("Zo speel je", 2, null,
                        I("Gooien", "De actieve speler gooit alle 6 dobbelstenen.", 1),
                        I("Wit voor iedereen", "Iedereen mág de som van de 2 witte dobbelstenen aankruisen.", 2),
                        I("Kleur voor de actieve speler", "Daarna mag de actieve speler 1 witte + 1 gekleurde combineren en aankruisen.", 3),
                        I("Van links naar rechts", "Je kruist per rij alleen naar rechts aan; overgeslagen vakjes vervallen.", 4)),
                    List("Speciale regels", 3, null,
                        I("Het slot", "Het laatste vakje (rechts) mag pas bij minstens 5 kruisjes in die rij; dat sluit de kleur.", 1),
                        I("Misworp", "Kun/wil je niets aankruisen als actieve speler? Zet een misworp: −5 punten elk.", 2)),
                    List("Einde", 4,
                        "Stopt zodra iemand 2 kleuren sluit of 4 misworpen heeft. Per rij: 1 kruis = 1, 2 = 3, 3 = 6 … min de misworpen."),
                },
                quickSetup: "Ieder krijgt een scoreblok en een pen. Leg de 6 dobbelstenen (2 witte + 4 kleuren) in het midden."),
        };
    }
}
