using Microsoft.EntityFrameworkCore;

using ValMati.SkillsPlayground.Api.Categories;

namespace ValMati.SkillsPlayground.Api.Data;

public sealed class LendingDbContext(DbContextOptions<LendingDbContext> options) : DbContext(options)
{
    public DbSet<Category> Categories => Set<Category>();
}
