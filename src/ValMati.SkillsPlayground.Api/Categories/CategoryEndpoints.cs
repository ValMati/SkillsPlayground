using Microsoft.EntityFrameworkCore;

using ValMati.SkillsPlayground.Api.Data;

namespace ValMati.SkillsPlayground.Api.Categories;

public static class CategoryEndpoints
{
    public static void MapCategoryEndpoints(this IEndpointRouteBuilder routes)
    {
        routes.MapPost("/categories", async (CreateCategoryRequest request, LendingDbContext db) =>
        {
            Dictionary<string, string[]> errors = Validate(request.Name, request.LoanPeriodDays);
            if (errors.Count > 0)
            {
                return Results.ValidationProblem(errors);
            }

            db.Categories.Add(new Category { Name = request.Name!, LoanPeriodDays = request.LoanPeriodDays });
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
            Dictionary<string, string[]> errors = Validate(request.Name, request.LoanPeriodDays);
            if (errors.Count > 0)
            {
                return Results.ValidationProblem(errors);
            }

            Category? category = await db.Categories.FindAsync(id);
            if (category is null)
            {
                return Results.NotFound();
            }

            category.Name = request.Name!;
            category.LoanPeriodDays = request.LoanPeriodDays;
            await db.SaveChangesAsync();

            return Results.NoContent();
        })
        .RequireAuthorization(policy => policy.RequireRole("Manager"));
    }

    private static Dictionary<string, string[]> Validate(string? name, int loanPeriodDays)
    {
        Dictionary<string, string[]> errors = [];

        if (string.IsNullOrWhiteSpace(name))
        {
            errors["name"] = ["A name is required."];
        }
        else if (name.Contains('\0'))
        {
            // PostgreSQL cannot store this character in text.
            errors["name"] = ["The name cannot contain the null character."];
        }

        if (loanPeriodDays < 1)
        {
            errors["loanPeriodDays"] = ["The Loan Period must be at least 1 day."];
        }

        return errors;
    }

    private sealed record EditCategoryRequest(string? Name, int LoanPeriodDays);

    private sealed record CreateCategoryRequest(string? Name, int LoanPeriodDays);

    private sealed record CategoryResponse(int Id, string Name, int LoanPeriodDays);
}
