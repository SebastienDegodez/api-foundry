using System.Text.RegularExpressions;
using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.TeamContext;

/// <summary>
/// One line of what a skill says (E4.1, §11 Données), read for a value given to a name: <c>apiKey: sk-…</c>,
/// <c>- token = x</c>, <c>"password": "…"</c>, <c>**apiKey**: sk-…</c>, <c>API key: sk-…</c>,
/// <c>export GITHUB_TOKEN=ghp_…</c>, or a table row <c>| token | abc |</c>. The value is on the same line. Untrusted
/// text: only the 128 characters before the first <c>:</c> or <c>=</c> are matched, by patterns that never backtrack
/// (Java's possessive quantifiers are atomic groups here), so a line of any length reads in linear time.
/// </summary>
internal sealed partial record SkillLine(string Text)
{
    internal const int LongestKey = 128;

    private const int KeyCell = 1;
    private const int ValueCell = 2;

    /// <summary>Whether this line gives a value to a credential name.</summary>
    public bool GivesACredential() => (Keyed() ?? Tabled()) is { } key && new CredentialName(key).IsCredential();

    /// <summary>The name a <c>:</c> or <c>=</c> gives a value to on this line.</summary>
    private string? Keyed() =>
        Sign() is >= 0 and <= LongestKey and var sign && !string.IsNullOrWhiteSpace(Text[(sign + 1)..]) ? Key(Text[..sign]) : null;

    private int Sign()
    {
        var colon = Text.IndexOf(':', StringComparison.Ordinal);
        var equals = Text.IndexOf('=', StringComparison.Ordinal);
        return colon < 0 || (equals >= 0 && equals < colon) ? equals : colon;
    }

    private static string? Key(string before)
    {
        var key = KeyName().Match(before, Decoration().Match(before).Length);
        return key.Success ? key.Groups[1].Value : null;
    }

    /// <summary>The name in the first cell of a table row whose second cell holds a value.</summary>
    private string? Tabled() =>
        TableRow().IsMatch(Text) && Text.Split('|', ValueCell + 2) is { Length: > ValueCell } cells
        && !string.IsNullOrWhiteSpace(cells[ValueCell])
            ? FirstCell(cells)
            : null;

    private static string FirstCell(string[] cells)
    {
        var key = cells[KeyCell].Trim();
        return key[..Math.Min(key.Length, LongestKey)];
    }

    [GeneratedRegex(@"\A(?>[ \t]*)(?>(?:[-*+>](?>[ \t]*))*)(?>(?:export(?>[ \t]+))?)")]
    private static partial Regex Decoration();

    [GeneratedRegex(@"\G(?>[*""'`]*)((?>[A-Za-z0-9_.-]+)(?>(?:(?>[ \t]+)(?>[A-Za-z0-9_.-]+)){0,2}))(?>[*""'`]*)(?>[ \t]*)\z")]
    private static partial Regex KeyName();

    [GeneratedRegex(@"\A[ \t]*\|")]
    private static partial Regex TableRow();
}
