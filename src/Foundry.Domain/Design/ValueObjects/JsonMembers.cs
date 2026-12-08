using System.Text;
using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>
/// The members of a JSON object written as text, in order: each name as written (with its quotes) and its value as text,
/// unparsed. Enough to set or remove one member without a JSON library (the domain depends on no library). Text that is
/// not an object has no member. A text that ends before it closes is refused with an
/// <see cref="IndexOutOfRangeException"/>.
/// </summary>
internal sealed class JsonMembers
{
    private readonly OrderedDictionary<string, string> members;

    private JsonMembers(OrderedDictionary<string, string> members)
    {
        this.members = members;
    }

    /// <summary>No member: what a text that is no object has.</summary>
    internal static JsonMembers None() => new(new OrderedDictionary<string, string>());

    internal static JsonMembers Of(string json)
    {
        var text = json.Trim();
        if (!text.StartsWith('{'))
        {
            return None();
        }

        var members = new OrderedDictionary<string, string>();
        var at = SkipSpaces(text, 1);
        while (at < text.Length && text[at] == '"')
        {
            var nameEnd = EndOfString(text, at);
            var valueStart = SkipSpaces(text, SkipSpaces(text, nameEnd) + 1);
            var valueEnd = EndOfValue(text, valueStart);
            members[text[at..nameEnd]] = text[valueStart..valueEnd].Trim();
            at = SkipSpaces(text, SkipSpaces(text, valueEnd) + 1);
        }

        return new JsonMembers(members);
    }

    /// <summary>
    /// The members of a JSON object read strictly, for a body Foundry judges (E2.9): its members separated by <c>,</c> up
    /// to the <c>}</c> that ends the text. Refused with an <see cref="ArgumentException"/> for a text that is not such an
    /// object, with an <see cref="IndexOutOfRangeException"/> or an <see cref="ArgumentOutOfRangeException"/> (what indexing and slicing
    /// a string raise) for a text that ends before it closes.
    /// </summary>
    internal static JsonMembers Object(string json)
    {
        var text = json.Trim();
        var members = new OrderedDictionary<string, string>();
        var at = SkipSpaces(text, 1);
        var closing = at;
        var more = true;
        while (more && text[at] == '"')
        {
            var nameEnd = EndOfString(text, at);
            var valueStart = SkipSpaces(text, SkipSpaces(text, nameEnd) + 1);
            var valueEnd = EndOfValue(text, valueStart);
            members[text[at..nameEnd]] = text[valueStart..valueEnd].Trim();
            closing = SkipSpaces(text, valueEnd);
            at = SkipSpaces(text, closing + 1);
            more = text[closing] == ',';
        }

        return !text.StartsWith('{') || closing != text.Length - 1 || text[closing] != '}'
            ? throw new ArgumentException(NotAnObject, nameof(json))
            : new JsonMembers(members);
    }

    /// <summary>The reason given when a text is not a JSON object.</summary>
    internal const string NotAnObject = "not-a-json-object";

    /// <summary>The names of its members as written, with their quotes, in order.</summary>
    internal IReadOnlyList<string> Names() => [.. members.Keys];

    /// <summary>The JSON text of a member name: quoted, quotes and backslashes escaped.</summary>
    internal static string Quoted(string name) => "\"" + name.Replace("\\", "\\\\").Replace("\"", "\\\"") + "\"";

    /// <summary>The JSON text of the member whose name is written so, quotes and escapes kept, as <see cref="Names"/> gives it.</summary>
    internal string Written(string name) => members[name];

    /// <summary>The JSON text of the member of that name; null when there is none.</summary>
    internal string? Member(string name) => members.TryGetValue(Quoted(name), out var value) ? value : null;

    internal string With(string name, string value)
    {
        var changed = OrderedMaps.Copy(members);
        changed[Quoted(name)] = value;
        return Text(changed);
    }

    internal string Without(string name)
    {
        var changed = OrderedMaps.Copy(members);
        changed.Remove(Quoted(name));
        return Text(changed);
    }

    private static string Text(IEnumerable<KeyValuePair<string, string>> members) =>
        "{" + string.Join(',', members.Select(member => member.Key + ":" + member.Value)) + "}";

    private static int SkipSpaces(string text, int at)
    {
        var next = at;
        while (next < text.Length && char.IsWhiteSpace(text[next]))
        {
            next++;
        }

        return next;
    }

    /// <summary>The index just after the string that opens at <paramref name="at"/>.</summary>
    private static int EndOfString(string text, int at)
    {
        var next = at + 1;
        while (text[next] != '"')
        {
            next += text[next] == '\\' ? 2 : 1;
        }

        return next + 1;
    }

    /// <summary>
    /// The index just after the value that starts at <paramref name="at"/>: a string, an object or an array with what they
    /// nest, or a literal up to the next <c>,</c> or <c>}</c>.
    /// </summary>
    private static int EndOfValue(string text, int at)
    {
        var depth = 0;
        var next = at;
        while (next < text.Length && !EndsValue(text[next], depth))
        {
            var current = text[next];
            depth += DepthChange(current);
            next = current == '"' ? EndOfString(text, next) : next + 1;
        }

        return next;
    }

    /// <summary>
    /// Whether this character, outside any string and at this depth, ends a value: a <c>,</c>, <c>}</c> or <c>]</c> that
    /// closes nothing it opened.
    /// </summary>
    private static bool EndsValue(char current, int depth) => depth <= 0 && current is ',' or '}' or ']';

    /// <summary>How this character, outside any string, changes the nesting depth.</summary>
    private static int DepthChange(char current) => current switch
    {
        '{' or '[' => 1,
        '}' or ']' => -1,
        _ => 0,
    };
}
