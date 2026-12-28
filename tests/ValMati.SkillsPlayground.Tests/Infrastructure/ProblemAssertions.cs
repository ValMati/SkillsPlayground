using System.Net;
using System.Net.Http.Json;

using AwesomeAssertions;

namespace ValMati.SkillsPlayground.Tests.Infrastructure;

public static class ProblemAssertions
{
    public static async Task<ProblemResponse> ShouldBeProblemAsync(
        HttpResponseMessage response, HttpStatusCode status)
    {
        response.StatusCode.Should().Be(status);
        response.Content.Headers.ContentType?.MediaType.Should().Be("application/problem+json");
        ProblemResponse? problem = await response.Content.ReadFromJsonAsync<ProblemResponse>();
        problem!.Status.Should().Be((int)status);

        return problem;
    }

    /// <summary>The request was refused as invalid input, naming the field at fault.</summary>
    public static async Task ShouldBeInvalidAsync(HttpResponseMessage response, string field)
    {
        ProblemResponse problem = await ShouldBeProblemAsync(response, HttpStatusCode.BadRequest);
        problem.Errors.Should().ContainKey(field);
    }
}
