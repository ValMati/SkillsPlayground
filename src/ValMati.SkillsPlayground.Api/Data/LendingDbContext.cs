using Microsoft.EntityFrameworkCore;

using ValMati.SkillsPlayground.Api.Categories;
using ValMati.SkillsPlayground.Api.Items;

namespace ValMati.SkillsPlayground.Api.Data;

public sealed class LendingDbContext(DbContextOptions<LendingDbContext> options) : DbContext(options)
{
    public DbSet<Category> Categories => Set<Category>();

    public DbSet<Item> Items => Set<Item>();

    public DbSet<Copy> Copies => Set<Copy>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // Across all Items: the identifier, whatever its case and surrounding spaces, tells a Copy apart from every other one.
        modelBuilder.Entity<Copy>().HasIndex(copy => copy.NormalizedIdentifier).IsUnique();
    }
}
