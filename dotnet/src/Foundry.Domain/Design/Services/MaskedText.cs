using System.Text.RegularExpressions;
using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>
/// Whether an observed value is one its sender masked (E2.15): a JSON string made only of <c>*</c>, <c>•</c>, <c>x</c>,
/// <c>X</c> or <c>#</c>, at least three of them with one that is not a letter, or at least four <c>x</c> or <c>X</c>
/// alone, so that a code such as <c>XXX</c> is not masked, or one of the words <c>redacted</c>, <c>masked</c>,
/// <c>hidden</c>, <c>removed</c>, <c>filtered</c>, in any case, in brackets or not. Traffic is untrusted: only a JSON
/// string of at most <see cref="Longest"/> characters is looked at, by a fixed expression of Foundry's own, never by a
/// pattern of a contract.
/// </summary>
internal static class MaskedText
{
    internal const int Longest = 64;

    /// <summary>
    /// Matched as a whole, as Java's <c>matches()</c> with <c>CASE_INSENSITIVE</c>, read in Java's dialect
    /// (<see cref="JavaPatternTranslation"/>): the case folding is ASCII only.
    /// </summary>
    private static readonly Regex Masked = new(
        JavaPatternTranslation.Of(
            @"\A(?i)(?:(?=.*[*•#])[*•xX#]{3,}|[xX]{4,}|[\[<({]?(?:redacted|masked|hidden|removed|filtered)[\]>)}]?)\z"),
        RegexOptions.CultureInvariant);

    internal static bool Masks(ExampleValue value) =>
        value.Json.Length <= Longest + 2 && value.IsText() && Masked.IsMatch(value.Text());
}
