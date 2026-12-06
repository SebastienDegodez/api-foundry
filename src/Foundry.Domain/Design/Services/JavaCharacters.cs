namespace Foundry.Domain.Design;

/// <summary>
/// Java's <c>Character.isLowerCase</c> and <c>isUpperCase</c> on a UTF-16 unit: the general category <c>Ll</c> (or
/// <c>Lu</c>) as .NET reads it, plus the Unicode property <c>Other_Lowercase</c> (or <c>Other_Uppercase</c>) of the
/// basic plane, which .NET's <c>char.IsLower</c> and <c>char.IsUpper</c> leave out (<c>ª</c>, <c>ʰ</c>, <c>ⓐ</c>,
/// <c>Ⅰ</c>).
/// </summary>
internal static class JavaCharacters
{
    private static readonly (char First, char Last)[] OtherLowercase =
    [
        ('ª', 'ª'), ('º', 'º'), ('ʰ', 'ʸ'), ('ˀ', 'ˁ'), ('ˠ', 'ˤ'),
        ('ͅ', 'ͅ'), ('ͺ', 'ͺ'), ('ჼ', 'ჼ'), ('ᴬ', 'ᵪ'), ('ᵸ', 'ᵸ'),
        ('ᶛ', 'ᶿ'), ('ⁱ', 'ⁱ'), ('ⁿ', 'ⁿ'), ('ₐ', 'ₜ'), ('ⅰ', 'ⅿ'),
        ('ⓐ', 'ⓩ'), ('ⱼ', 'ⱽ'), ('ꚜ', 'ꚝ'), ('ꝰ', 'ꝰ'), ('ꟸ', 'ꟹ'),
        ('ꭜ', 'ꭟ'), ('ꭩ', 'ꭩ'),
    ];

    private static readonly (char First, char Last)[] OtherUppercase = [('Ⅰ', 'Ⅿ'), ('Ⓐ', 'Ⓩ')];

    internal static bool IsLowerCase(char character) =>
        char.IsLower(character) || OtherLowercase.Any(range => character >= range.First && character <= range.Last);

    internal static bool IsUpperCase(char character) =>
        char.IsUpper(character) || OtherUppercase.Any(range => character >= range.First && character <= range.Last);
}
