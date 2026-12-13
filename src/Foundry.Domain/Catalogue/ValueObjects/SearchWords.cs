using System.Text.RegularExpressions;
using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Catalogue;

/// <summary>
/// The words of a name, or of a text typed in the search of the catalogue (FR-106, Q1): without accents and in lower case,
/// cut at every sign that is neither a letter nor a digit (<c>-</c>, <c>.</c>, <c>_</c>, <c>/</c>, a space…) and at the
/// capitals of a camel-case name: <c>refundId</c> is <c>refund</c>, <c>id</c>; <c>HTTPStatus</c> is <c>http</c>,
/// <c>status</c>; a digit stays with the letters before it (<c>R12</c> is <c>r12</c>). A text typed finds a name when each of
/// its words starts a word of the name; it is the name exactly when both have the same words.
/// </summary>
public sealed partial record SearchWords(ValueList<string> Words)
{
    /// <summary>The words of this text, in their order; none when it holds no letter nor digit.</summary>
    public static SearchWords Of(string text) =>
        new([.. Word().Matches(Unaccented.Of(text)).Select(word => word.Value.ToLowerInvariant())]);

    /// <summary>Whether no word was typed: nothing to search.</summary>
    public bool IsBlank() => Words.Count == 0;

    /// <summary>Whether these words are those of the other name, in the same order: an exact match (Q2).</summary>
    public bool IsExactly(SearchWords other) => Words.Equals(other.Words);

    /// <summary>
    /// A run of capitals before a capitalized word (<c>HTTP</c> of <c>HTTPStatus</c>); a word of small letters, its capital
    /// first if any, with its digits (<c>Status</c>, <c>refund</c>, <c>R12</c>); a run of capitals and digits.
    /// </summary>
    [GeneratedRegex(@"\p{Lu}+(?=\p{Lu}\p{Ll})|\p{Lu}?[\p{Ll}\p{Lo}\p{Lm}\p{Nd}]+|\p{Lu}+\p{Nd}*", RegexOptions.CultureInvariant)]
    private static partial Regex Word();
}
