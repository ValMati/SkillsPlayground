using System.Net;
using System.Net.Http.Json;

using AwesomeAssertions;

using ValMati.SkillsPlayground.Tests.Infrastructure;

using static ValMati.SkillsPlayground.Tests.Infrastructure.CategoryRequests;
using static ValMati.SkillsPlayground.Tests.Infrastructure.ProblemAssertions;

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

    [Fact]
    public async Task CreateItemShouldBeForbiddenWhenCallerIsNotManager()
    {
        using HttpClient manager = api.CreateManagerClient();
        using HttpClient user = api.CreateUserClient();
        CategoryResponse category = await CreateCategoryAsync(manager);
        string name = $"Pixel 8 {Guid.NewGuid():N}";

        using HttpResponseMessage creation = await user.PostAsJsonAsync(
            "/items", new { name, categoryId = category.Id });

        await ShouldBeProblemAsync(creation, HttpStatusCode.Forbidden);

        List<ItemResponse>? items = await user.GetFromJsonAsync<List<ItemResponse>>("/items");

        items.Should().NotContain(listed => listed.Name == name);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("  ")]
    [InlineData("Pix\u0000el")]
    public async Task CreateItemShouldBeInvalidWhenNameBreaksAFieldRule(string? name)
    {
        using HttpClient manager = api.CreateManagerClient();
        CategoryResponse category = await CreateCategoryAsync(manager);

        using HttpResponseMessage creation = await manager.PostAsJsonAsync(
            "/items", new { name, categoryId = category.Id });

        await ShouldBeInvalidAsync(creation, "name");

        List<ItemResponse>? items = await manager.GetFromJsonAsync<List<ItemResponse>>("/items");

        items.Should().NotContain(listed => listed.Category.Id == category.Id);
    }

    [Fact]
    public async Task CreateItemShouldBeInvalidWhenCategoryDoesNotExist()
    {
        using HttpClient manager = api.CreateManagerClient();

        using HttpResponseMessage creation = await manager.PostAsJsonAsync(
            "/items", new { name = "Pixel 8", categoryId = int.MaxValue });

        await ShouldBeInvalidAsync(creation, "categoryId");
    }

    [Fact]
    public async Task EditItemShouldChangeNameAndCategoryWhenCallerIsManager()
    {
        using HttpClient manager = api.CreateManagerClient();
        using HttpClient user = api.CreateUserClient();
        int id = await CreateItemAsync(manager);
        CategoryResponse newCategory = await CreateCategoryAsync(manager);
        string newName = $"Pixel 9 {Guid.NewGuid():N}";

        using HttpResponseMessage edit = await manager.PutAsJsonAsync(
            $"/items/{id}", new { name = newName, categoryId = newCategory.Id });

        edit.StatusCode.Should().Be(HttpStatusCode.NoContent);

        List<ItemResponse>? items = await user.GetFromJsonAsync<List<ItemResponse>>("/items");

        items.Should().ContainSingle(listed => listed.Id == id)
            .Which.Should().Be(new ItemResponse(id, newName, newCategory));
    }

    [Fact]
    public async Task EditItemShouldBeForbiddenWhenCallerIsNotManager()
    {
        using HttpClient manager = api.CreateManagerClient();
        using HttpClient user = api.CreateUserClient();
        int id = await CreateItemAsync(manager);
        ItemResponse before = (await user.GetFromJsonAsync<List<ItemResponse>>("/items"))!.Single(item => item.Id == id);

        using HttpResponseMessage edit = await user.PutAsJsonAsync(
            $"/items/{id}", new { name = "Changed", categoryId = before.Category.Id });

        await ShouldBeProblemAsync(edit, HttpStatusCode.Forbidden);

        List<ItemResponse>? items = await user.GetFromJsonAsync<List<ItemResponse>>("/items");

        items.Should().Contain(before);
    }

    [Fact]
    public async Task EditItemShouldBeNotFoundWhenItemDoesNotExist()
    {
        using HttpClient manager = api.CreateManagerClient();
        CategoryResponse category = await CreateCategoryAsync(manager);

        using HttpResponseMessage edit = await manager.PutAsJsonAsync(
            $"/items/{int.MaxValue}", new { name = "Pixel 8", categoryId = category.Id });

        await ShouldBeProblemAsync(edit, HttpStatusCode.NotFound);
    }

    [Theory]
    [InlineData(null, true, "name")]
    [InlineData("  ", true, "name")]
    [InlineData("Pix\u0000el", true, "name")]
    [InlineData("Pixel 9", false, "categoryId")]
    public async Task EditItemShouldBeInvalidWhenInputBreaksAFieldRule(
        string? newName, bool categoryExists, string field)
    {
        using HttpClient manager = api.CreateManagerClient();
        int id = await CreateItemAsync(manager);
        ItemResponse before = (await manager.GetFromJsonAsync<List<ItemResponse>>("/items"))!
            .Single(item => item.Id == id);
        int categoryId = categoryExists ? before.Category.Id : int.MaxValue;

        using HttpResponseMessage edit = await manager.PutAsJsonAsync(
            $"/items/{id}", new { name = newName, categoryId });

        await ShouldBeInvalidAsync(edit, field);

        List<ItemResponse>? items = await manager.GetFromJsonAsync<List<ItemResponse>>("/items");

        items.Should().Contain(before);
    }

    [Fact]
    public async Task AddCopyShouldShowItOnTheItemWhenCallerIsManager()
    {
        using HttpClient manager = api.CreateManagerClient();
        using HttpClient user = api.CreateUserClient();
        int id = await CreateItemAsync(manager);
        string first = $"PX-{Guid.NewGuid():N}";
        string second = $"PX-{Guid.NewGuid():N}";

        using HttpResponseMessage firstAddition = await manager.PostAsJsonAsync(
            $"/items/{id}/copies", new { identifier = first });
        using HttpResponseMessage secondAddition = await manager.PostAsJsonAsync(
            $"/items/{id}/copies", new { identifier = second });

        firstAddition.StatusCode.Should().Be(HttpStatusCode.Created);
        secondAddition.StatusCode.Should().Be(HttpStatusCode.Created);

        ItemDetailsResponse? item = await user.GetFromJsonAsync<ItemDetailsResponse>($"/items/{id}");

        item!.Copies.Select(copy => copy.Identifier).Should().BeEquivalentTo(first, second);
    }

    [Fact]
    public async Task AddCopyShouldBeForbiddenWhenCallerIsNotManager()
    {
        using HttpClient manager = api.CreateManagerClient();
        using HttpClient user = api.CreateUserClient();
        int id = await CreateItemAsync(manager);

        using HttpResponseMessage addition = await user.PostAsJsonAsync(
            $"/items/{id}/copies", new { identifier = $"PX-{Guid.NewGuid():N}" });

        await ShouldBeProblemAsync(addition, HttpStatusCode.Forbidden);

        ItemDetailsResponse? item = await user.GetFromJsonAsync<ItemDetailsResponse>($"/items/{id}");

        item!.Copies.Should().BeEmpty();
    }

    [Fact]
    public async Task AddCopyShouldBeNotFoundWhenItemDoesNotExist()
    {
        using HttpClient manager = api.CreateManagerClient();

        using HttpResponseMessage addition = await manager.PostAsJsonAsync(
            $"/items/{int.MaxValue}/copies", new { identifier = $"PX-{Guid.NewGuid():N}" });

        await ShouldBeProblemAsync(addition, HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task GetItemShouldBeNotFoundWhenItemDoesNotExist()
    {
        using HttpClient user = api.CreateUserClient();

        using HttpResponseMessage lookup = await user.GetAsync($"/items/{int.MaxValue}");

        await ShouldBeProblemAsync(lookup, HttpStatusCode.NotFound);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("  ")]
    [InlineData("PX\u00001")]
    public async Task AddCopyShouldBeInvalidWhenIdentifierBreaksAFieldRule(string? identifier)
    {
        using HttpClient manager = api.CreateManagerClient();
        int id = await CreateItemAsync(manager);

        using HttpResponseMessage addition = await manager.PostAsJsonAsync($"/items/{id}/copies", new { identifier });

        await ShouldBeInvalidAsync(addition, "identifier");

        ItemDetailsResponse? item = await manager.GetFromJsonAsync<ItemDetailsResponse>($"/items/{id}");

        item!.Copies.Should().BeEmpty();
    }

    [Theory]
    [InlineData("  PX 1-", "  ")]
    [InlineData("PX    1-", "")]
    [InlineData("\tPX \u00a0 1-", "\n")]
    public async Task AddCopyShouldShowItWithoutExtraSpacesWhenIdentifierHasThem(string prefix, string trailing)
    {
        using HttpClient manager = api.CreateManagerClient();
        int id = await CreateItemAsync(manager);
        string suffix = Guid.NewGuid().ToString("N");

        using HttpResponseMessage addition = await manager.PostAsJsonAsync(
            $"/items/{id}/copies", new { identifier = prefix + suffix + trailing });

        addition.StatusCode.Should().Be(HttpStatusCode.Created);

        ItemDetailsResponse? item = await manager.GetFromJsonAsync<ItemDetailsResponse>($"/items/{id}");

        item!.Copies.Select(copy => copy.Identifier).Should().Equal($"PX 1-{suffix}");
    }

    [Fact]
    public async Task AddCopyShouldShowItOnTheItemWhenIdentifierHasTheMaximumLength()
    {
        using HttpClient manager = api.CreateManagerClient();
        int id = await CreateItemAsync(manager);
        string identifier = Guid.NewGuid().ToString("N").PadRight(100, 'x');

        // The surrounding spaces are not kept, so they do not count.
        using HttpResponseMessage addition = await manager.PostAsJsonAsync(
            $"/items/{id}/copies", new { identifier = $"  {identifier}  " });

        addition.StatusCode.Should().Be(HttpStatusCode.Created);

        ItemDetailsResponse? item = await manager.GetFromJsonAsync<ItemDetailsResponse>($"/items/{id}");

        item!.Copies.Select(copy => copy.Identifier).Should().Equal(identifier);
    }

    [Fact]
    public async Task AddCopyShouldBeInvalidWhenIdentifierIsOverTheMaximumLength()
    {
        using HttpClient manager = api.CreateManagerClient();
        int id = await CreateItemAsync(manager);
        string identifier = Guid.NewGuid().ToString("N").PadRight(101, 'x');

        using HttpResponseMessage addition = await manager.PostAsJsonAsync($"/items/{id}/copies", new { identifier });

        await ShouldBeInvalidAsync(addition, "identifier");

        ItemDetailsResponse? item = await manager.GetFromJsonAsync<ItemDetailsResponse>($"/items/{id}");

        item!.Copies.Should().BeEmpty();
    }

    [Fact]
    public async Task AddCopyShouldBeRefusedWhenIdentifierIsAlreadyInUse()
    {
        using HttpClient manager = api.CreateManagerClient();
        int id = await CreateItemAsync(manager);
        int otherId = await CreateItemAsync(manager);
        string identifier = $"PX-{Guid.NewGuid():N}";
        using HttpResponseMessage first = await manager.PostAsJsonAsync($"/items/{id}/copies", new { identifier });
        first.EnsureSuccessStatusCode();

        using HttpResponseMessage sameItem = await manager.PostAsJsonAsync($"/items/{id}/copies", new { identifier });
        using HttpResponseMessage otherItem = await manager.PostAsJsonAsync(
            $"/items/{otherId}/copies", new { identifier });

        foreach (HttpResponseMessage refusal in new[] { sameItem, otherItem })
        {
            ProblemResponse problem = await ShouldBeProblemAsync(refusal, HttpStatusCode.Conflict);
            problem.Type.Should().Be("urn:lending:rule:copy-identifier-in-use");
        }

        ItemDetailsResponse? item = await manager.GetFromJsonAsync<ItemDetailsResponse>($"/items/{id}");
        ItemDetailsResponse? other = await manager.GetFromJsonAsync<ItemDetailsResponse>($"/items/{otherId}");

        item!.Copies.Should().ContainSingle();
        other!.Copies.Should().BeEmpty();
    }

    [Theory]
    [InlineData("", "px 1-", "")]
    [InlineData("", "PX 1-", "")]
    [InlineData("  ", "Px 1-", "")]
    [InlineData("", "Px 1-", "  ")]
    [InlineData("\t", "Px 1-", "\u00a0")]
    [InlineData("", "Px    1-", "")]
    [InlineData("", "Px\t\u00a01-", "")]
    public async Task AddCopyShouldBeRefusedWhenIdentifierDiffersOnlyInExtraSpacesOrCase(
        string leading, string prefix, string trailing)
    {
        using HttpClient manager = api.CreateManagerClient();
        int id = await CreateItemAsync(manager);
        string suffix = Guid.NewGuid().ToString("N");
        string identifier = $"Px 1-{suffix}";
        using HttpResponseMessage first = await manager.PostAsJsonAsync($"/items/{id}/copies", new { identifier });
        first.EnsureSuccessStatusCode();

        using HttpResponseMessage second = await manager.PostAsJsonAsync(
            $"/items/{id}/copies", new { identifier = leading + prefix + suffix + trailing });

        ProblemResponse problem = await ShouldBeProblemAsync(second, HttpStatusCode.Conflict);
        problem.Type.Should().Be("urn:lending:rule:copy-identifier-in-use");

        ItemDetailsResponse? item = await manager.GetFromJsonAsync<ItemDetailsResponse>($"/items/{id}");

        item!.Copies.Select(copy => copy.Identifier).Should().Equal(identifier);
    }

    [Theory]
    [InlineData("Px1-")]
    [InlineData("P x 1-")]
    public async Task AddCopyShouldShowItOnTheItemWhenIdentifierDiffersInInnerSpaces(string prefix)
    {
        using HttpClient manager = api.CreateManagerClient();
        int id = await CreateItemAsync(manager);
        string suffix = Guid.NewGuid().ToString("N");
        string identifier = $"Px 1-{suffix}";
        using HttpResponseMessage first = await manager.PostAsJsonAsync($"/items/{id}/copies", new { identifier });
        first.EnsureSuccessStatusCode();

        using HttpResponseMessage second = await manager.PostAsJsonAsync(
            $"/items/{id}/copies", new { identifier = prefix + suffix });

        second.StatusCode.Should().Be(HttpStatusCode.Created);

        ItemDetailsResponse? item = await manager.GetFromJsonAsync<ItemDetailsResponse>($"/items/{id}");

        item!.Copies.Select(copy => copy.Identifier).Should().BeEquivalentTo(identifier, prefix + suffix);
    }

    [Fact]
    public async Task ListItemsShouldBeUnauthorizedWhenCallerIsUnknown()
    {
        using HttpClient anonymous = api.CreateAnonymousClient();

        using HttpResponseMessage listing = await anonymous.GetAsync("/items");

        await ShouldBeProblemAsync(listing, HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task GetItemShouldBeUnauthorizedWhenCallerIsUnknown()
    {
        using HttpClient anonymous = api.CreateAnonymousClient();

        using HttpResponseMessage lookup = await anonymous.GetAsync("/items/1");

        await ShouldBeProblemAsync(lookup, HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task CreateItemShouldBeUnauthorizedWhenCallerIsUnknown()
    {
        using HttpClient anonymous = api.CreateAnonymousClient();

        using HttpResponseMessage creation = await anonymous.PostAsJsonAsync(
            "/items", new { name = "Pixel 8", categoryId = 1 });

        await ShouldBeProblemAsync(creation, HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task EditItemShouldBeUnauthorizedWhenCallerIsUnknown()
    {
        using HttpClient anonymous = api.CreateAnonymousClient();

        using HttpResponseMessage edit = await anonymous.PutAsJsonAsync(
            "/items/1", new { name = "Pixel 8", categoryId = 1 });

        await ShouldBeProblemAsync(edit, HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task AddCopyShouldBeUnauthorizedWhenCallerIsUnknown()
    {
        using HttpClient anonymous = api.CreateAnonymousClient();

        using HttpResponseMessage addition = await anonymous.PostAsJsonAsync(
            "/items/1/copies", new { identifier = "PX-1" });

        await ShouldBeProblemAsync(addition, HttpStatusCode.Unauthorized);
    }

    private static async Task<int> CreateItemAsync(HttpClient manager)
    {
        CategoryResponse category = await CreateCategoryAsync(manager);
        string name = $"Pixel 8 {Guid.NewGuid():N}";

        using HttpResponseMessage creation = await manager.PostAsJsonAsync(
            "/items", new { name, categoryId = category.Id });
        creation.EnsureSuccessStatusCode();

        List<ItemResponse>? items = await manager.GetFromJsonAsync<List<ItemResponse>>("/items");

        return items!.Single(listed => listed.Name == name).Id;
    }

    private sealed record ItemResponse(int Id, string Name, CategoryResponse Category);

    private sealed record ItemDetailsResponse(
        int Id, string Name, CategoryResponse Category, List<CopyResponse> Copies);

    private sealed record CopyResponse(int Id, string Identifier);
}
