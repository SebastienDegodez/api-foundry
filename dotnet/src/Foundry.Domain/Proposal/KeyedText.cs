using System.Text.RegularExpressions;
using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Proposal;

/// <summary>
/// The text of a team folder file with each list item also written beside its key, <c>key: item</c>, as the checks
/// of E1.10 read a key and its value on one line: a list under its key (<c>user.pwd:</c> then <c>- hunter2</c>) or a
/// flow list (<c>user.pwd: [hunter2]</c>) hides no credential.
/// </summary>
internal sealed record KeyedText(string Text)
{
    private static readonly Regex Key = new(@"^[ \t\n\x0B\f\r]*([^ \t\n\x0B\f\r#\-\[{][^:#]*?)[ \t\n\x0B\f\r]*:[ \t\n\x0B\f\r]*(.*)$", RegexOptions.CultureInvariant);
    private static readonly Regex Item = new(@"^[ \t\n\x0B\f\r]*-[ \t\n\x0B\f\r]+(.*)$", RegexOptions.CultureInvariant);
    private static readonly Regex Flow = new(@"^\[(.*)][ \t\n\x0B\f\r]*$", RegexOptions.CultureInvariant);

    internal string WithItemsBesideTheirKeys()
    {
        List<string> keyed = [];
        string key = "";
        foreach (string line in Split(Text))
        {
            key = KeyOf(line) ?? key;
            keyed.AddRange(Items(key, line));
        }

        return Text + "\n" + string.Join("\n", keyed);
    }

    /// <summary>Java's <c>text.split("\\R")</c>: trailing empty parts are dropped.</summary>
    private static List<string> Split(string text)
    {
        if (text.Length == 0)
        {
            return [""];
        }

        List<string> parts = [.. Regex.Split(text, @"\r\n|[\n\u000B\u000C\r\u0085\u2028\u2029]")];
        while (parts.Count > 0 && parts[^1].Length == 0)
        {
            parts.RemoveAt(parts.Count - 1);
        }

        return parts;
    }

    private static string? KeyOf(string line)
    {
        Match matched = Key.Match(line);
        return matched.Success ? matched.Groups[1].Value : null;
    }

    private static List<string> Items(string key, string line)
    {
        IEnumerable<string> listed = Item.Matches(line).Select(item => item.Groups[1].Value);
        IEnumerable<string> flow = Key.Matches(line).Select(matched => Flow.Match(matched.Groups[2].Value))
            .Where(items => items.Success).SelectMany(items => items.Groups[1].Value.Split(','));
        return [.. listed.Concat(flow).Select(PlainText.Strip).Where(item => item.Length > 0)
            .Select(item => key + ": " + item)];
    }
}
