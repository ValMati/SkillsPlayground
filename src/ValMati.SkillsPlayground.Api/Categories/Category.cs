namespace ValMati.SkillsPlayground.Api.Categories;

/// <summary>
/// A grouping of Items that sets their Loan Period.
/// </summary>
public sealed class Category
{
    public int Id { get; set; }

    public required string Name { get; set; }

    public required int LoanPeriodDays { get; set; }
}
