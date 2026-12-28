using Microsoft.EntityFrameworkCore;

using ValMati.SkillsPlayground.Api.Data;

namespace ValMati.SkillsPlayground.Api.Items;

public static class ItemEndpoints
{
    public static void MapItemEndpoints(this IEndpointRouteBuilder routes)
    {
        routes.MapPost("/items", async (CreateItemRequest request, LendingDbContext db) =>
        {
            Dictionary<string, string[]> errors = await ValidateAsync(request.Name, request.CategoryId, db);
            if (errors.Count > 0)
            {
                return Results.ValidationProblem(errors);
            }

            db.Items.Add(new Item { Name = request.Name!, CategoryId = request.CategoryId });
            await db.SaveChangesAsync();

            return Results.Created();
        })
        .RequireAuthorization(policy => policy.RequireRole("Manager"));

        routes.MapPut("/items/{id:int}", async (int id, EditItemRequest request, LendingDbContext db) =>
        {
            Dictionary<string, string[]> errors = await ValidateAsync(request.Name, request.CategoryId, db);
            if (errors.Count > 0)
            {
                return Results.ValidationProblem(errors);
            }

            Item? item = await db.Items.FindAsync(id);
            if (item is null)
            {
                return Results.NotFound();
            }

            item.Name = request.Name!;
            item.CategoryId = request.CategoryId;
            await db.SaveChangesAsync();

            return Results.NoContent();
        })
        .RequireAuthorization(policy => policy.RequireRole("Manager"));

        routes.MapGet("/items", async (LendingDbContext db) => await db.Items
            .Select(item => new ItemResponse(
                item.Id,
                item.Name,
                new ItemCategoryResponse(item.Category!.Id, item.Category.Name, item.Category.LoanPeriodDays)))
            .ToListAsync())
        .RequireAuthorization();
    }

    private static async Task<Dictionary<string, string[]>> ValidateAsync(
        string? name, int categoryId, LendingDbContext db)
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

        if (!await db.Categories.AnyAsync(category => category.Id == categoryId))
        {
            errors["categoryId"] = ["The Category does not exist."];
        }

        return errors;
    }

    private sealed record EditItemRequest(string? Name, int CategoryId);

    private sealed record CreateItemRequest(string? Name, int CategoryId);

    private sealed record ItemResponse(int Id, string Name, ItemCategoryResponse Category);

    private sealed record ItemCategoryResponse(int Id, string Name, int LoanPeriodDays);
}
