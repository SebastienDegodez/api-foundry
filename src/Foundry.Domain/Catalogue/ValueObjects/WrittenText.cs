using System.Globalization;
using System.Text.RegularExpressions;

namespace Foundry.Domain.Catalogue;

/// <summary>
/// A text of a contract as one looks for a name in it (FR-602): its words and its paths, whatever escapes them, an address
/// (<c>%7Bid%7D</c>), HTML (<c>&amp;#46;</c>), Markdown (<c>internal\_note</c>) or JSON (<c>\nnote</c>).
/// </summary>
internal sealed partial record WrittenText(WrittenWords Words, WrittenPaths Paths)
{
    internal static WrittenText Of(string text)
    {
        var plain = WithJsonRead(HtmlEntities.Decoded(Uri.UnescapeDataString(text)));
        return new(WrittenWords.Of(plain), WrittenPaths.Of(plain));
    }

    [GeneratedRegex(@"\\(?:u(?<code>[0-9a-fA-F]{4})|[bfnrt])")]
    private static partial Regex JsonEscape { get; }

    /// <summary>The text, then the same as JSON reads it when it escapes a character: which of the two it is, nothing says.</summary>
    private static string WithJsonRead(string text) => JsonEscape.IsMatch(text) ? text + "\n" + JsonEscape.Replace(text, Unescaped) : text;

    private static string Unescaped(Match escape) =>
        escape.Groups["code"] is { Success: true, Value: var code } ? ((char)int.Parse(code, NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture)).ToString() : " ";
}

/// <summary>
/// The letters and the digits of a text, in lower case, and where a word may start among them: after anything else, at a
/// capital, the last one of a run of them (<c>ICheckoutService</c>), and between a letter and a digit (<c>CheckoutService2</c>).
/// </summary>
internal sealed class WrittenWords
{
    private readonly string letters;
    private readonly bool[] starts;

    private WrittenWords(string letters, bool[] starts)
    {
        this.letters = letters;
        this.starts = starts;
    }

    internal static WrittenWords Of(string text) =>
        new(NameLetters.Of(text), [.. Enumerable.Range(0, text.Length).Where(place => char.IsLetterOrDigit(text[place])).Select(place => StartsAt(text, place)), true]);

    /// <summary>Each place where the text writes this name whole: <c>city</c> is in <c>billing.city</c>, not in <c>capacity</c>.</summary>
    internal IEnumerable<int> PlacesOf(string name) => NameLetters.PlacesIn(letters, name).Where(place => IsWhole(place, name));

    /// <summary>Every name the text may write whole, by its letters, of this many letters at most.</summary>
    internal IEnumerable<string> NamesUpTo(int longest) => Enumerable.Range(0, letters.Length).Where(place => starts[place]).SelectMany(place => NamesFrom(place, longest));

    private IEnumerable<string> NamesFrom(int place, int longest) =>
        Enumerable.Range(1, Math.Min(longest, letters.Length - place)).Where(length => EndsAt(place + length)).Select(length => letters.Substring(place, length));

    /// <summary>Whether the text writes this name whole at this place.</summary>
    internal bool WritesAt(int place, string name) =>
        place >= 0 && string.CompareOrdinal(letters, place, name, 0, name.Length) == 0 && IsWhole(place, name);

    private bool IsWhole(int place, string name) => starts[place] && EndsAt(place + name.Length);

    /// <summary>Whether a name ends there, in the singular or with the <c>s</c> of the plural.</summary>
    private bool EndsAt(int end) => starts[end] || (letters[end] == 's' && starts[end + 1]);

    private static bool StartsAt(string text, int place) =>
        place == 0 || !char.IsLetterOrDigit(text[place - 1]) || char.IsDigit(text[place]) != char.IsDigit(text[place - 1])
        || (char.IsUpper(text[place]) && (!char.IsUpper(text[place - 1]) || (place + 1 < text.Length && char.IsLower(text[place + 1]))));
}

/// <summary>The paths a text writes, each by the letters of its segments: <c>https:</c>, <c>api.acme.example</c>, <c>v1</c>, <c>methods</c>, <c>{id}</c>.</summary>
internal sealed class WrittenPaths
{
    /// <summary>What ends a path; a brace, a colon or a <c>&lt;</c> may start a parameter.</summary>
    private const string Ends = " \t\r\n\u00A0\"'`,;|()[]?#";

    private readonly IReadOnlyList<IReadOnlyList<string>> paths;

    private WrittenPaths(IEnumerable<IReadOnlyList<string>> paths)
    {
        this.paths = [.. paths];
    }

    internal static WrittenPaths Of(string text) =>
        new(text.Split(Ends.ToCharArray(), StringSplitOptions.RemoveEmptyEntries).Where(path => path.Contains('/', StringComparison.Ordinal))
            .Select(path => (IReadOnlyList<string>)[.. path.Split('/').Select(Segment)]));

    /// <summary>Whether one of them is, or holds, this hidden path where no shown path more precise is written.</summary>
    internal bool Write(HiddenPath hidden) => paths.Any(path => Enumerable.Range(0, path.Count).Any(place => Tells(path, place, hidden)));

    private static bool Tells(IReadOnlyList<string> path, int place, HiddenPath hidden)
    {
        var count = hidden.Address.Path.Segments.Count;
        return place + count > 1 && hidden.Address.Path.IsWrittenAt(path, place) && !hidden.Shown.Any(shown => shown.IsWrittenAround(path, place, count));
    }

    /// <summary>The letters of a written segment, without the tag that follows it; as written when it has none: <c>*</c>.</summary>
    private static string Segment(string written)
    {
        var tag = written.IndexOf('<', StringComparison.Ordinal);
        var segment = tag > 0 ? written[..tag] : written;
        return NameLetters.Of(segment) is { Length: > 0 } letters ? letters : segment;
    }
}
