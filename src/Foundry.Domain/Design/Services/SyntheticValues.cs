using System.Text.RegularExpressions;

namespace Foundry.Domain.Design;

/// <summary>
/// Whether an observed value is synthetic (E4.7): one the generators of PRD §9 and the documentation ranges reserve for
/// examples, so it never enriches a dictionary. An e-mail address or a URI whose host is <c>example.com</c>,
/// <c>example.org</c>, <c>example.net</c> or below them, or under the top-level domains <c>example</c>, <c>test</c>,
/// <c>invalid</c>, <c>localhost</c>; an IPv4 address of <c>192.0.2.0/24</c>, <c>198.51.100.0/24</c> or
/// <c>203.0.113.0/24</c>, alone or as the host of a URI. Only Foundry's own fixed expressions read the value (Java's,
/// case-insensitive on ASCII letters only, <c>\d</c> and <c>\s</c> ASCII, <c>.</c> stopping at line terminators).
/// </summary>
internal static partial class SyntheticValues
{
    private const string Address = "(?:192\\.0\\.2|198\\.51\\.100|203\\.0\\.113)\\.[0-9]{1,3}";
    private const string Host = "(?:" + Address + "|(?:[a-z0-9-]+\\.)*(?:example\\.(?:com|org|net)|example|test|invalid|localhost))";
    private const string Space = " \\t\\n\\x0B\\f\\r";

    internal static bool Holds(string value) => Synthetic().IsMatch(AsciiCase.Lowered(value));

    [GeneratedRegex("^(?:" + Address + "|[^@" + Space + "]+@" + Host + "|[a-z][a-z0-9+.-]*://(?:[^@/" + Space + "]*@)?" + Host
        + "(?::[0-9]+)?(?:[/?#][^\\n\\r\\u0085\\u2028\\u2029]*)?)\\z", RegexOptions.CultureInvariant)]
    private static partial Regex Synthetic();
}
