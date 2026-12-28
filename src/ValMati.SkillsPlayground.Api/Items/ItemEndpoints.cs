using Microsoft.EntityFrameworkCore;

using Npgsql;

using ValMati.SkillsPlayground.Api.Data;

namespace ValMati.SkillsPlayground.Api.Items;

public static class ItemEndpoints
{
    // Far longer than any label, and short enough for the database to index.
    private const int MaxIdentifierLength = 100;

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
            Dictionary<string, string[]> errors = ValidateIdentifier(request.Identifier);
            if (errors.Count > 0)
            {
                return Results.ValidationProblem(errors);
            }

            if (!await db.Items.AnyAsync(item => item.Id == id))
            {
                return Results.NotFound();
            }

            db.Copies.Add(new Copy { ItemId = id, Identifier = request.Identifier! });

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

    private static Dictionary<string, string[]> ValidateIdentifier(string? identifier)
    {
        Dictionary<string, string[]> errors = [];

        if (string.IsNullOrWhiteSpace(identifier))
        {
            errors["identifier"] = ["An identifier is required."];
        }
        else if (identifier.Contains('\0'))
        {
            // PostgreSQL cannot store this character in text.
            errors["identifier"] = ["The identifier cannot contain the null character."];
        }
        else if (identifier.Length > MaxIdentifierLength)
        {
            errors["identifier"] = [$"The identifier cannot be longer than {MaxIdentifierLength} characters."];
        }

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
