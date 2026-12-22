using Microsoft.EntityFrameworkCore;

using ValMati.SkillsPlayground.Api.Data;

namespace ValMati.SkillsPlayground.Api.Categories;

public static class CategoryEndpoints
{
    public static void MapCategoryEndpoints(this IEndpointRouteBuilder routes)
    {
        routes.MapPost("/categories", async (CreateCategoryRequest request, LendingDbContext db) =>
        {
            db.Categories.Add(new Category { Name = request.Name, LoanPeriodDays = request.LoanPeriodDays });
            await db.SaveChangesAsync();

            return Results.Created();
        })
        .RequireAuthorization(policy => policy.RequireRole("Manager"));

        routes.MapGet("/categories", async (LendingDbContext db) => await db.Categories
            .Select(category => new CategoryResponse(category.Name, category.LoanPeriodDays))
            .ToListAsync());
    }

    private sealed record CreateCategoryRequest(string Name, int LoanPeriodDays);

    private sealed record CategoryResponse(string Name, int LoanPeriodDays);
}
