using ValMati.SkillsPlayground.Api.Categories;

namespace ValMati.SkillsPlayground.Api.Items;

/// <summary>
/// A kind of thing that can be borrowed.
/// </summary>
public sealed class Item
{
    public int Id { get; set; }

    public required string Name { get; set; }

    public required int CategoryId { get; set; }

    public Category? Category { get; set; }

    public List<Copy> Copies { get; } = [];
}
