namespace ValMati.SkillsPlayground.Api.Items;

/// <summary>
/// One physical, individually identifiable unit of an Item.
/// </summary>
public sealed class Copy
{
    public int Id { get; set; }

    /// <summary>The identifier as the Manager wrote it.</summary>
    public required string Identifier
    {
        get;
        set
        {
            field = value;
            NormalizedIdentifier = Normalize(value);
        }
    }

    /// <summary>
    /// What tells Copies apart: the identifier without white space and in upper case.
    /// </summary>
    public string NormalizedIdentifier { get; private set; } = "";

    public required int ItemId { get; set; }

    private static string Normalize(string identifier) =>
        string.Concat(identifier.Where(character => !char.IsWhiteSpace(character))).ToUpperInvariant();
}
