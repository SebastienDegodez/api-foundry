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
        value.Json.Length <= Longest + 2 && value.IsText() && Masked().IsMatch(value.Text());

    /// <summary>
    /// Whether a JSON text holds, anywhere, a string its sender masked: a value Foundry did not replace.
    /// </summary>
    internal static bool AnyIn(string json) => JsonStrings().Matches(json).Any(found => Masks(new ExampleValue(found.Value)));

    /// <summary>Each JSON string of a text, quotes included; a bounded expression, linear in the text.</summary>
    [GeneratedRegex(@"""(?:[^""\\]|\\.)*""", RegexOptions.CultureInvariant)]
    private static partial Regex JsonStrings();

    /// <summary>Matched as a whole, in any case.</summary>
    [GeneratedRegex(@"\A(?:(?=.*[*•#])[*•xX#]{3,}|[xX]{4,}|[\[<({]?(?:redacted|masked|hidden|removed|filtered)[\]>)}]?)\z", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Masked();
}
