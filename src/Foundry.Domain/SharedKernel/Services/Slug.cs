namespace Foundry.Domain.SharedKernel;

/// <summary>
/// The rule of a slug, shared by the names that each name one folder or one file and no other: lower-case letters, digits
/// and hyphens, starting with a letter or a digit.
/// </summary>
public static class Slug
{
    public static bool IsSlug(string? text) =>
        !string.IsNullOrEmpty(text) && IsStart(text[0]) && text.All(IsSlugCharacter);

    private static bool IsStart(char character) => char.IsAsciiLetterLower(character) || char.IsAsciiDigit(character);

    private static bool IsSlugCharacter(char character) => IsStart(character) || character == '-';
}
