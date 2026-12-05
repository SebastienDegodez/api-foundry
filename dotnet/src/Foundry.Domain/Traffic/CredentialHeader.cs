using System.Text.RegularExpressions;
using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Traffic;

/// <summary>
/// The headers that carry a credential, and when their value is masked (§11 Données, E2.17): a recording keeps none of
/// these, and refuses one whose value its author did not mask; a repeated header is masked only when each of its values
/// is. A value is masked when it is empty or, after an optional scheme word (<c>Bearer </c>), made only of <c>*</c>,
/// <c>•</c>, <c>x</c>, <c>X</c>, <c>#</c> or <c>.</c>, or one of the words <c>redacted</c>, <c>masked</c>,
/// <c>hidden</c>, <c>removed</c>, <c>filtered</c>, in brackets or not; a scheme word alone (<c>Bearer</c>) carries
/// nothing either.
/// </summary>
internal static partial class CredentialHeader
{
    private static readonly HashSet<string> Names = new(
    [
        "authorization", "proxy-authorization", "cookie", "set-cookie", "x-api-key", "api-key", "x-auth-token",
        "x-foundry-token", "x-csrf-token", "x-amz-security-token", "ocp-apim-subscription-key", "x-goog-api-key",
    ], StringComparer.Ordinal);

    /// <summary>Whether a header of that lower-case name carries a credential.</summary>
    internal static bool Carries(string name) => Names.Contains(name);

    /// <summary>
    /// Whether that header carries a credential its author did not mask: one of its values, a repeated header's values
    /// joined by commas, not masked.
    /// </summary>
    internal static bool Exposes(string name, string value) => Carries(name) && !IsMasked(value);

    /// <summary>Whether every comma-separated part of the value is masked.</summary>
    internal static bool IsMasked(string value) =>
        value.Split(',').All(part => Masked().IsMatch(AsciiLowerCase(PlainText.Strip(part))));

    /// <summary>
    /// The Java pattern is case-insensitive for ASCII letters only: those are lowered, the pattern written in lower case.
    /// </summary>
    private static string AsciiLowerCase(string text) =>
        string.Concat(text.Select(character => char.IsAsciiLetterUpper(character) ? char.ToLowerInvariant(character) : character));

    [GeneratedRegex("^(?:(?:[a-z][a-z0-9-]*[ \\t\\n\\x0B\\f\\r]+)?(?:[*•x#.]*|[\\[<({]?(?:redacted|masked|hidden|removed|filtered)[\\]>)}]?)|bearer|basic|digest|negotiate|token)\\z", RegexOptions.CultureInvariant)]
    private static partial Regex Masked();
}
