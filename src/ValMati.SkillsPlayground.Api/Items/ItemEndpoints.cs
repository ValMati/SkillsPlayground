using Microsoft.EntityFrameworkCore;

using ValMati.SkillsPlayground.Api.Data;

namespace ValMati.SkillsPlayground.Api.Items;

public static class ItemEndpoints
{
    public static void MapItemEndpoints(this IEndpointRouteBuilder routes)
    {
        routes.MapPost("/items", async (CreateItemRequest request, LendingDbContext db) =>
        {
            db.Items.Add(new Item { Name = request.Name!, CategoryId = request.CategoryId });
            await db.SaveChangesAsync();

            return Results.Created();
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

    private sealed record CreateItemRequest(string? Name, int CategoryId);

    private sealed record ItemResponse(int Id, string Name, ItemCategoryResponse Category);

    private sealed record ItemCategoryResponse(int Id, string Name, int LoanPeriodDays);
}
