namespace ValMati.SkillsPlayground.Api.Items;

/// <summary>
/// One physical, individually identifiable unit of an Item.
/// </summary>
public sealed class Copy
{
    public int Id { get; set; }

    public required string Identifier { get; set; }

    public required int ItemId { get; set; }
}
