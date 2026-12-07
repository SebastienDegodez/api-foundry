using System.Globalization;
using System.Text;
using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>
/// The name of a path parameter (<c>orderId</c>): a letter or <c>_</c> first, then letters, digits, <c>_</c>, <c>-</c>
/// or <c>.</c>; refused with <see cref="PathPatternInvalidException"/> otherwise (E2.8). Letters and digits are
/// Unicode's, read by code point (<c>\p{L}</c>, <c>\p{Nd}</c>).
/// </summary>
public sealed record ParameterName
{
    private const string IdentifierSuffix = "Id";

    private static readonly string[] GenericWords = ["param", "parameter", "arg", "argument", "var", "variable", "p"];

    public ParameterName(string value)
    {
        Value = Valid(value) ? value : throw new PathPatternInvalidException(value);
    }

    internal static ParameterName Identifier { get; } = new("id");

    public string Value { get; }

    /// <summary>The expression <c>[\p{L}_][\p{L}\p{Nd}_.-]*</c>, whole.</summary>
    internal static bool Valid(string value)
    {
        var runes = value.EnumerateRunes().ToList();
        return runes.Count > 0 && (Rune.IsLetter(runes[0]) || runes[0].Value == '_')
            && runes.Skip(1).All(rune => Rune.IsLetter(rune) || Rune.IsDigit(rune) || rune.Value is '_' or '.' or '-');
    }

    /// <summary>
    /// The name of the parameter after the word before it: its last word singular, the words in lower camel case,
    /// <c>Id</c> appended (<c>order-lines</c> → <c>orderLineId</c>); <c>id</c> when the word holds no letter.
    /// </summary>
    internal static ParameterName After(PathSegment word)
    {
        var words = Words(word.Decoded()).Select(word => word.ToLowerInvariant()).ToList();
        return words.Count != 0 ? new ParameterName(CamelCase(words) + IdentifierSuffix) : Identifier;
    }

    /// <summary>The runs of letters and digits: the text split on <c>[^\p{L}\p{Nd}]+</c>, empty parts left
    /// out.</summary>
    private static string[] Words(string text) =>
        string.Concat(text.EnumerateRunes().Select(rune => Rune.IsLetter(rune) || Rune.IsDigit(rune) ? rune.ToString() : "\0"))
            .Split('\0', StringSplitOptions.RemoveEmptyEntries);

    private static string CamelCase(List<string> words)
    {
        var singular = words.Take(words.Count - 1).Append(PluralEnding.SingularOf(words[^1])).ToList();
        return singular[0] + string.Concat(singular.Skip(1).Select(Capitalized));
    }

    private static string Capitalized(string word) => word[..1].ToUpperInvariant() + word[1..];

    /// <summary>Whether the name says nothing of what it holds: <c>param</c>, <c>param1</c>, <c>arg2</c>, <c>p3</c>… (E2.8).</summary>
    internal bool Generic()
    {
        string lowered = AsciiCase.Lowered(Value);
        return GenericWords.Any(generic => lowered.StartsWith(generic, StringComparison.Ordinal)
            && lowered[generic.Length..].EnumerateRunes().All(Rune.IsDigit));
    }

    /// <summary>This name followed by its rank in a pattern that already uses it (<c>cartId2</c>).</summary>
    internal ParameterName Ranked(int rank) => new(Value + rank.ToString(CultureInfo.InvariantCulture));
}
