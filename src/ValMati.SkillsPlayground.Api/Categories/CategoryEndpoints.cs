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
            .Select(category => new CategoryResponse(category.Id, category.Name, category.LoanPeriodDays))
            .ToListAsync())
        .RequireAuthorization();

        routes.MapPut("/categories/{id:int}", async (int id, EditCategoryRequest request, LendingDbContext db) =>
        {
            Category? category = await db.Categories.FindAsync(id);
            if (category is null)
            {
                return Results.NotFound();
            }

            category.Name = request.Name;
            category.LoanPeriodDays = request.LoanPeriodDays;
            await db.SaveChangesAsync();

            return Results.NoContent();
        })
        .RequireAuthorization(policy => policy.RequireRole("Manager"));
    }

    private sealed record EditCategoryRequest(string Name, int LoanPeriodDays);

    private sealed record CreateCategoryRequest(string Name, int LoanPeriodDays);

    private sealed record CategoryResponse(int Id, string Name, int LoanPeriodDays);
}
