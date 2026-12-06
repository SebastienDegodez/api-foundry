using System.Text.RegularExpressions;

namespace Foundry.Domain.Proposal;

/// <summary>
/// The text of a team folder file with each list item also written beside its key, <c>key: item</c>, as the checks
/// of E1.10 read a key and its value on one line: a list under its key (<c>user.pwd:</c> then <c>- hunter2</c>) or a
/// flow list (<c>user.pwd: [hunter2]</c>) hides no credential.
/// </summary>
internal sealed partial record KeyedText(string Text)
{
    [GeneratedRegex(@"^\s*([^\s#\-\[{][^:#]*?)\s*:\s*(.*)$", RegexOptions.CultureInvariant)]
    private static partial Regex Key { get; }

    [GeneratedRegex(@"^\s*-\s+(.*)$", RegexOptions.CultureInvariant)]
    private static partial Regex Item { get; }

    [GeneratedRegex(@"^\[(.*)]\s*$", RegexOptions.CultureInvariant)]
    private static partial Regex Flow { get; }

    internal string WithItemsBesideTheirKeys()
    {
        List<string> keyed = [];
        string key = "";
        foreach (string line in TextLines.Of(Text))
        {
            key = KeyOf(line) ?? key;
            keyed.AddRange(Items(key, line));
        }

        return Text + "\n" + string.Join("\n", keyed);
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
        return [.. listed.Concat(flow).Select(text => text.Trim()).Where(item => item.Length > 0)
            .Select(item => key + ": " + item)];
    }
}
