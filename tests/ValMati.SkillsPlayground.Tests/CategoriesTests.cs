using System.Net;
using System.Net.Http.Json;
using System.Text;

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

        await ShouldBeProblemAsync(creation, HttpStatusCode.Forbidden);

        List<CategoryResponse>? categories = await user.GetFromJsonAsync<List<CategoryResponse>>("/categories");

        categories.Should().NotContain(listed => listed.Name == name);
    }

    [Fact]
    public async Task EditCategoryShouldChangeNameAndLoanPeriodWhenCallerIsManager()
    {
        using HttpClient manager = api.CreateManagerClient();
        using HttpClient user = api.CreateUserClient();
        string newName = $"Novels {Guid.NewGuid():N}";
        int id = await CreateCategoryAsync(manager, $"Books {Guid.NewGuid():N}");

        using HttpResponseMessage edit = await manager.PutAsJsonAsync(
            $"/categories/{id}", new { name = newName, loanPeriodDays = 30 });

        edit.StatusCode.Should().Be(HttpStatusCode.NoContent);

        List<CategoryResponse>? categories = await user.GetFromJsonAsync<List<CategoryResponse>>("/categories");

        CategoryResponse category = categories.Should().ContainSingle(listed => listed.Id == id).Which;
        category.Name.Should().Be(newName);
        category.LoanPeriodDays.Should().Be(30);
    }

    [Fact]
    public async Task EditCategoryShouldBeForbiddenWhenCallerIsNotManager()
    {
        using HttpClient manager = api.CreateManagerClient();
        using HttpClient user = api.CreateUserClient();
        string name = $"Tablets {Guid.NewGuid():N}";
        int id = await CreateCategoryAsync(manager, name);

        using HttpResponseMessage edit = await user.PutAsJsonAsync(
            $"/categories/{id}", new { name = "Changed", loanPeriodDays = 30 });

        await ShouldBeProblemAsync(edit, HttpStatusCode.Forbidden);

        List<CategoryResponse>? categories = await user.GetFromJsonAsync<List<CategoryResponse>>("/categories");

        CategoryResponse category = categories.Should().ContainSingle(listed => listed.Id == id).Which;
        category.Should().Be(new CategoryResponse(id, name, 14));
    }

    [Fact]
    public async Task EditCategoryShouldBeNotFoundWhenCategoryDoesNotExist()
    {
        using HttpClient manager = api.CreateManagerClient();

        using HttpResponseMessage edit = await manager.PutAsJsonAsync(
            $"/categories/{int.MaxValue}", new { name = "Monitors", loanPeriodDays = 14 });

        await ShouldBeProblemAsync(edit, HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task ListCategoriesShouldBeUnauthorizedWhenCallerIsUnknown()
    {
        using HttpClient anonymous = api.CreateAnonymousClient();

        using HttpResponseMessage listing = await anonymous.GetAsync("/categories");

        await ShouldBeProblemAsync(listing, HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task CreateCategoryShouldBeUnauthorizedWhenCallerIsUnknown()
    {
        using HttpClient anonymous = api.CreateAnonymousClient();

        using HttpResponseMessage creation = await anonymous.PostAsJsonAsync(
            "/categories", new { name = "Cameras", loanPeriodDays = 14 });

        await ShouldBeProblemAsync(creation, HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task EditCategoryShouldBeUnauthorizedWhenCallerIsUnknown()
    {
        using HttpClient anonymous = api.CreateAnonymousClient();

        using HttpResponseMessage edit = await anonymous.PutAsJsonAsync(
            "/categories/1", new { name = "Cameras", loanPeriodDays = 14 });

        await ShouldBeProblemAsync(edit, HttpStatusCode.Unauthorized);
    }

    [Theory]
    [InlineData(null, 14, "name")]
    [InlineData("  ", 14, "name")]
    [InlineData("Headphones", 0, "loanPeriodDays")]
    [InlineData("Headphones", -1, "loanPeriodDays")]
    [InlineData("Head\u0000phones", 14, "name")]
    public async Task CreateCategoryShouldBeInvalidWhenInputBreaksAFieldRule(
        string? name, int loanPeriodDays, string field)
    {
        using HttpClient manager = api.CreateManagerClient();

        using HttpResponseMessage creation = await manager.PostAsJsonAsync("/categories", new { name, loanPeriodDays });

        creation.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        creation.Content.Headers.ContentType?.MediaType.Should().Be("application/problem+json");
        ProblemResponse? problem = await creation.Content.ReadFromJsonAsync<ProblemResponse>();
        problem!.Errors.Should().ContainKey(field);
    }

    [Theory]
    [InlineData(null, 14, "name")]
    [InlineData("  ", 14, "name")]
    [InlineData("Speakers", 0, "loanPeriodDays")]
    [InlineData("Speakers", -1, "loanPeriodDays")]
    [InlineData("Speak\u0000ers", 14, "name")]
    public async Task EditCategoryShouldBeInvalidWhenInputBreaksAFieldRule(
        string? newName, int loanPeriodDays, string field)
    {
        using HttpClient manager = api.CreateManagerClient();
        string name = $"Speakers {Guid.NewGuid():N}";
        int id = await CreateCategoryAsync(manager, name);

        using HttpResponseMessage edit = await manager.PutAsJsonAsync(
            $"/categories/{id}", new { name = newName, loanPeriodDays });

        edit.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        edit.Content.Headers.ContentType?.MediaType.Should().Be("application/problem+json");
        ProblemResponse? problem = await edit.Content.ReadFromJsonAsync<ProblemResponse>();
        problem!.Errors.Should().ContainKey(field);

        List<CategoryResponse>? categories = await manager.GetFromJsonAsync<List<CategoryResponse>>("/categories");

        categories.Should().Contain(new CategoryResponse(id, name, 14));
    }

    [Fact]
    public async Task CreateCategoryShouldBeInvalidWhenBodyIsNotValidJson()
    {
        using HttpClient manager = api.CreateManagerClient();
        using StringContent body = new("{ not json", Encoding.UTF8, "application/json");

        using HttpResponseMessage creation = await manager.PostAsync("/categories", body);

        await ShouldBeProblemAsync(creation, HttpStatusCode.BadRequest);
    }

    private static async Task ShouldBeProblemAsync(HttpResponseMessage response, HttpStatusCode status)
    {
        response.StatusCode.Should().Be(status);
        response.Content.Headers.ContentType?.MediaType.Should().Be("application/problem+json");
        ProblemResponse? problem = await response.Content.ReadFromJsonAsync<ProblemResponse>();
        problem!.Status.Should().Be((int)status);
    }

    private static async Task<int> CreateCategoryAsync(HttpClient manager, string name)
    {
        using HttpResponseMessage creation = await manager.PostAsJsonAsync(
            "/categories", new { name, loanPeriodDays = 14 });
        creation.EnsureSuccessStatusCode();

        List<CategoryResponse>? categories = await manager.GetFromJsonAsync<List<CategoryResponse>>("/categories");

        return categories!.Single(listed => listed.Name == name).Id;
    }

    private sealed record CategoryResponse(int Id, string Name, int LoanPeriodDays);

    private sealed record ProblemResponse(int Status, Dictionary<string, string[]>? Errors);
}
