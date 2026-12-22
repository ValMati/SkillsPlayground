using System.Net;

using AwesomeAssertions;

using ValMati.SkillsPlayground.Tests.Infrastructure;

namespace ValMati.SkillsPlayground.Tests;

public sealed class ErrorsTests(ApiFixture api) : IClassFixture<ApiFixture>
{
    [Fact]
    public async Task ListCategoriesShouldBeServerErrorWithoutDetailsWhenDatabaseDoesNotExist()
    {
        using HttpClient user = api.CreateUserClientWithMissingDatabase();

        using HttpResponseMessage listing = await user.GetAsync("/categories");

        listing.StatusCode.Should().Be(HttpStatusCode.InternalServerError);
        listing.Content.Headers.ContentType?.MediaType.Should().Be("application/problem+json");
        string body = await listing.Content.ReadAsStringAsync();
        body.Should().NotContainAny("Exception", "Npgsql", "3D000", ApiFixture.MissingDatabaseName);
    }
}
