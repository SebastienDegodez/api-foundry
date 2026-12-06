using System.Text.RegularExpressions;

namespace Foundry.Domain.Design;

/// <summary>
/// Whether an observed value is one its sender masked (E2.15): a JSON string made only of <c>*</c>, <c>•</c>, <c>x</c>,
/// <c>X</c> or <c>#</c>, at least three of them with one that is not a letter, or at least four <c>x</c> or <c>X</c>
/// alone, so that a code such as <c>XXX</c> is not masked, or one of the words <c>redacted</c>, <c>masked</c>,
/// <c>hidden</c>, <c>removed</c>, <c>filtered</c>, in any case, in brackets or not. Traffic is untrusted: only a JSON
/// string of at most <see cref="Longest"/> characters is looked at, by a fixed expression of Foundry's own, never by a
/// pattern of a contract.
/// </summary>
internal static partial class MaskedText
{
    internal const int Longest = 64;

    internal static bool Masks(ExampleValue value) =>
        value.Json.Length <= Longest + 2 && value.IsText() && Masked().IsMatch(AsciiCase.Lowered(value.Text()));

    /// <summary>Java <c>matches()</c>, case-insensitive on ASCII letters: Java's <c>.</c> stops at every line terminator.</summary>
    [GeneratedRegex("^(?:(?=[^\\n\\r\\u0085\\u2028\\u2029]*[*•#])[*•x#]{3,}|x{4,}|[\\[<({]?(?:redacted|masked|hidden|removed|filtered)[\\]>)}]?)\\z", RegexOptions.CultureInvariant)]
    private static partial Regex Masked();
}
