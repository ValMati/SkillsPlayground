using Microsoft.EntityFrameworkCore;

using Npgsql;

using ValMati.SkillsPlayground.Api.Data;
using ValMati.SkillsPlayground.Api.Validation;

namespace ValMati.SkillsPlayground.Api.Items;

public static class ItemEndpoints
{
    // Decided limit (see Identifier in GLOSSARY.md): far longer than any label, and short enough to index.
    private const int MaxIdentifierLength = 100;

    public static void MapItemEndpoints(this IEndpointRouteBuilder routes)
    {
        routes.MapPost("/items", async (CreateItemRequest request, LendingDbContext db) =>
        {
            Dictionary<string, string[]> errors = await ValidateItemFieldsAsync(request.Name, request.CategoryId, db);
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
            Dictionary<string, string[]> errors = await ValidateItemFieldsAsync(request.Name, request.CategoryId, db);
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

        routes.MapGet("/items/{id:int}", async (int id, LendingDbContext db) =>
        {
            ItemDetailsResponse? found = await db.Items
                .Where(item => item.Id == id)
                .Select(item => new ItemDetailsResponse(
                    item.Id,
                    item.Name,
                    new ItemCategoryResponse(item.Category!.Id, item.Category.Name, item.Category.LoanPeriodDays),
                    item.Copies.Select(copy => new CopyResponse(copy.Id, copy.Identifier)).ToList()))
                .SingleOrDefaultAsync();

            return found is null ? Results.NotFound() : Results.Ok(found);
        })
        .RequireAuthorization();

        routes.MapPost("/items/{id:int}/copies", async (int id, AddCopyRequest request, LendingDbContext db) =>
        {
            string identifier = Copy.TidyIdentifier(request.Identifier ?? "");
            Dictionary<string, string[]> errors = ValidateCopyIdentifier(identifier);
            if (errors.Count > 0)
            {
                return Results.ValidationProblem(errors);
            }

            if (!await db.Items.AnyAsync(item => item.Id == id))
            {
                return Results.NotFound();
            }

            db.Copies.Add(new Copy { ItemId = id, Identifier = identifier });

            // The database decides, so that two simultaneous requests cannot both use an identifier.
            try
            {
                await db.SaveChangesAsync();
            }
            catch (DbUpdateException exception)
                when (exception.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
            {
                return Results.Problem(
                    detail: "Another Copy already has this identifier.",
                    statusCode: StatusCodes.Status409Conflict,
                    type: "urn:lending:rule:copy-identifier-in-use");
            }

            return Results.Created();
        })
        .RequireAuthorization(policy => policy.RequireRole("Manager"));
    }

    private static async Task<Dictionary<string, string[]>> ValidateItemFieldsAsync(
        string? name, int categoryId, LendingDbContext db)
    {
        Dictionary<string, string[]> errors = [];

        errors.CheckRequiredText("name", name, "A name is required.");

        if (!await db.Categories.AnyAsync(category => category.Id == categoryId))
        {
            errors["categoryId"] = ["The Category does not exist."];
        }

        return errors;
    }

    private static Dictionary<string, string[]> ValidateCopyIdentifier(string identifier)
    {
        Dictionary<string, string[]> errors = [];

        errors.CheckRequiredText("identifier", identifier, "An identifier is required.", MaxIdentifierLength);

        return errors;
    }

    private sealed record AddCopyRequest(string? Identifier);

    private sealed record ItemDetailsResponse(
        int Id, string Name, ItemCategoryResponse Category, List<CopyResponse> Copies);

    private sealed record CopyResponse(int Id, string Identifier);

    private sealed record EditItemRequest(string? Name, int CategoryId);

    private sealed record CreateItemRequest(string? Name, int CategoryId);

    private sealed record ItemResponse(int Id, string Name, ItemCategoryResponse Category);

    private sealed record ItemCategoryResponse(int Id, string Name, int LoanPeriodDays);
}
