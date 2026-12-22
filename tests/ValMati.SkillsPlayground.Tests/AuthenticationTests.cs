using System.Net;

using AwesomeAssertions;

using ValMati.SkillsPlayground.Tests.Infrastructure;

namespace ValMati.SkillsPlayground.Tests;

public sealed class AuthenticationTests(ApiFixture api) : IClassFixture<ApiFixture>
{
    [Fact]
    public async Task ListCategoriesShouldBeUnauthorizedWhenNoSignInMethodIsChosen()
    {
        using HttpClient client = api.CreateClientWithoutTestAuthentication();

        using HttpResponseMessage listing = await client.GetAsync("/categories");

        listing.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }
}
