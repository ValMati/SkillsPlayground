using System.Net.Http.Json;

namespace ValMati.SkillsPlayground.Tests.Infrastructure;

public static class CategoryRequests
{
    /// <summary>Creates a Category with a 14-day Loan Period and returns it as it is listed.</summary>
    public static async Task<CategoryResponse> CreateCategoryAsync(HttpClient manager, string? name = null)
    {
        name ??= $"Phones {Guid.NewGuid():N}";

        using HttpResponseMessage creation = await manager.PostAsJsonAsync(
            "/categories", new { name, loanPeriodDays = 14 });
        creation.EnsureSuccessStatusCode();

        List<CategoryResponse>? categories = await manager.GetFromJsonAsync<List<CategoryResponse>>("/categories");

        return categories!.Single(listed => listed.Name == name);
    }
}
