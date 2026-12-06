using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>
/// The API's file-name stem: its name and version in lower case, words joined by <c>-</c>; « API Pastry » 2.0 gives
/// <c>api-pastry-2.0</c>.
/// </summary>
public sealed record ApiSlug(string Value)
{
    private const char Separator = ' ';

    public static ApiSlug Of(ApiIdentity api)
    {
        var words = PlainText.LowerCaseRoot(api.DisplayName()).Select(character => IsWordCharacter(character) ? character : Separator);
        return new ApiSlug(string.Join('-', new string([.. words]).Split(Separator, StringSplitOptions.RemoveEmptyEntries)));
    }

    /// <summary>A word is made of ASCII letters and digits and of <c>.</c> (Java's <c>\p{Alnum}</c> reads ASCII only).</summary>
    private static bool IsWordCharacter(char character) => char.IsAsciiLetterOrDigit(character) || character == '.';
}
