using System.Net.Http.Json;

using AwesomeAssertions;

using ValMati.SkillsPlayground.Tests.Infrastructure;

namespace ValMati.SkillsPlayground.Tests;

// Its own class, so that restarting the application does not disturb other tests.
public sealed class PersistenceTests(ApiFixture api) : IClassFixture<ApiFixture>
{
    [Fact]
    public async Task ListCategoriesShouldKeepThemWhenApplicationRestarts()
    {
        string name = $"Laptops {Guid.NewGuid():N}";

        using (HttpClient manager = api.CreateManagerClient())
        {
            using HttpResponseMessage creation = await manager.PostAsJsonAsync(
                "/categories", new { name, loanPeriodDays = 14 });
            creation.EnsureSuccessStatusCode();
        }

        await api.RestartApplicationAsync();

        using HttpClient user = api.CreateUserClient();
        List<CategoryResponse>? categories = await user.GetFromJsonAsync<List<CategoryResponse>>("/categories");

        categories.Should().ContainSingle(listed => listed.Name == name && listed.LoanPeriodDays == 14);
    }

    private sealed record CategoryResponse(string Name, int LoanPeriodDays);
}
