using GameRules.Api.Models;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace GameRules.Api.Data;

public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
        : base(options) { }

    public DbSet<Game> Games => Set<Game>();
    public DbSet<Section> Sections => Set<Section>();
    public DbSet<Item> Items => Set<Item>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<Game>(e =>
        {
            e.Property(g => g.Name).HasMaxLength(200).IsRequired();
            e.Property(g => g.Slug).HasMaxLength(220).IsRequired();
            e.HasIndex(g => g.Slug).IsUnique();
            e.Property(g => g.Description).HasMaxLength(1000);

            e.HasOne(g => g.CreatedBy)
                .WithMany()
                .HasForeignKey(g => g.CreatedById)
                .OnDelete(DeleteBehavior.SetNull);

            e.HasMany(g => g.Sections)
                .WithOne(s => s.Game!)
                .HasForeignKey(s => s.GameId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<Section>(e =>
        {
            e.Property(s => s.Title).HasMaxLength(200).IsRequired();
            e.Property(s => s.Type).HasMaxLength(20).IsRequired().HasDefaultValue(SectionTypes.List);

            e.HasMany(s => s.Items)
                .WithOne(i => i.Section!)
                .HasForeignKey(i => i.SectionId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<Item>(e =>
        {
            e.Property(i => i.Title).HasMaxLength(200).IsRequired();
        });
    }
}
