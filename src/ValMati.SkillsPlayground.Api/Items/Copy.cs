namespace ValMati.SkillsPlayground.Api.Items;

/// <summary>
/// One physical, individually identifiable unit of an Item.
/// </summary>
public sealed class Copy
{
    public int Id { get; set; }

    /// <summary>Kept without extra spaces: see <see cref="TidyIdentifier"/>.</summary>
    public required string Identifier
    {
        get;
        set
        {
            field = TidyIdentifier(value);
            NormalizedIdentifier = field.ToUpperInvariant();
        }
    }

    /// <summary>What tells Copies apart: the identifier in upper case.</summary>
    public string NormalizedIdentifier { get; private set; } = "";

    public required int ItemId { get; set; }

    /// <summary>
    /// Removes leading and trailing white space, and leaves a single space for each run of it in between.
    /// </summary>
    public static string TidyIdentifier(string identifier) =>
        string.Join(' ', identifier.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
}
