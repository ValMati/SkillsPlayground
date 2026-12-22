using System.Net;
using System.Net.Http.Json;

using AwesomeAssertions;

using ValMati.SkillsPlayground.Tests.Infrastructure;

namespace ValMati.SkillsPlayground.Tests;

public sealed class CategoriesTests(ApiFixture api) : IClassFixture<ApiFixture>
{
    [Fact]
    public async Task CreateCategoryShouldListItToUsersWhenCallerIsManager()
    {
        using HttpClient manager = api.CreateManagerClient();
        using HttpClient user = api.CreateUserClient();
        string name = $"Laptops {Guid.NewGuid():N}";

        using HttpResponseMessage creation = await manager.PostAsJsonAsync(
            "/categories", new { name, loanPeriodDays = 14 });

        creation.StatusCode.Should().Be(HttpStatusCode.Created);

        List<CategoryResponse>? categories = await user.GetFromJsonAsync<List<CategoryResponse>>("/categories");

        CategoryResponse category = categories.Should().ContainSingle(listed => listed.Name == name).Which;
        category.LoanPeriodDays.Should().Be(14);
    }

    [Fact]
    public async Task CreateCategoryShouldBeForbiddenWhenCallerIsNotManager()
    {
        using HttpClient user = api.CreateUserClient();
        string name = $"Phones {Guid.NewGuid():N}";

        using HttpResponseMessage creation = await user.PostAsJsonAsync(
            "/categories", new { name, loanPeriodDays = 14 });

        creation.StatusCode.Should().Be(HttpStatusCode.Forbidden);

        List<CategoryResponse>? categories = await user.GetFromJsonAsync<List<CategoryResponse>>("/categories");

        categories.Should().NotContain(listed => listed.Name == name);
    }

    private sealed record CategoryResponse(string Name, int LoanPeriodDays);
}
