namespace ValMati.SkillsPlayground.Api.Validation;

public static class TextFieldRules
{
    /// <summary>
    /// Records under <paramref name="field"/> the first rule of a required text that the value breaks, if any.
    /// </summary>
    public static void CheckRequiredText(
        this Dictionary<string, string[]> errors,
        string field,
        string? value,
        string requiredMessage,
        int maxLength = int.MaxValue)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            errors[field] = [requiredMessage];
        }
        else if (value.Contains('\0'))
        {
            // PostgreSQL cannot store this character in text.
            errors[field] = [$"The {field} cannot contain the null character."];
        }
        else if (value.Length > maxLength)
        {
            errors[field] = [$"The {field} cannot be longer than {maxLength} characters."];
        }
    }
}
