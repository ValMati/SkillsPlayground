using System.Net;
using System.Net.Http.Json;

using AwesomeAssertions;

using ValMati.SkillsPlayground.Tests.Infrastructure;

namespace ValMati.SkillsPlayground.Tests;

public sealed class ItemsTests(ApiFixture api) : IClassFixture<ApiFixture>
{
    [Fact]
    public async Task CreateItemShouldListItWithItsCategoryWhenCallerIsManager()
    {
        using HttpClient manager = api.CreateManagerClient();
        using HttpClient user = api.CreateUserClient();
        CategoryResponse category = await CreateCategoryAsync(manager);
        string name = $"Pixel 8 {Guid.NewGuid():N}";

        using HttpResponseMessage creation = await manager.PostAsJsonAsync(
            "/items", new { name, categoryId = category.Id });

        creation.StatusCode.Should().Be(HttpStatusCode.Created);

        List<ItemResponse>? items = await user.GetFromJsonAsync<List<ItemResponse>>("/items");

        ItemResponse item = items.Should().ContainSingle(listed => listed.Name == name).Which;
        item.Category.Should().Be(category);
    }

    private static async Task<CategoryResponse> CreateCategoryAsync(HttpClient manager)
    {
        string name = $"Phones {Guid.NewGuid():N}";

        using HttpResponseMessage creation = await manager.PostAsJsonAsync(
            "/categories", new { name, loanPeriodDays = 14 });
        creation.EnsureSuccessStatusCode();

        List<CategoryResponse>? categories = await manager.GetFromJsonAsync<List<CategoryResponse>>("/categories");

        return categories!.Single(listed => listed.Name == name);
    }

    private sealed record CategoryResponse(int Id, string Name, int LoanPeriodDays);

    private sealed record ItemResponse(int Id, string Name, CategoryResponse Category);
}
