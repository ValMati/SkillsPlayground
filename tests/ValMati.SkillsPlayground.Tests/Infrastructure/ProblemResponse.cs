namespace ValMati.SkillsPlayground.Tests.Infrastructure;

public sealed record ProblemResponse(int Status, string? Type, Dictionary<string, string[]>? Errors);
