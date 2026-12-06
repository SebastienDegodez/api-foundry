using System.Text.RegularExpressions;

namespace Foundry.Domain.Design;

/// <summary>
/// The shapes of a secret, those the delivery checks look for (E1.10): keys and tokens told by their shape, and
/// credentials written as a key and its value, on one line (<c>[ \t]*</c>, never across lines). A placeholder
/// (<c>&lt;token&gt;</c>, <c>${PASSWORD}</c>, <c>{{token}}</c>, <c>****</c>) is none. Only a text of at most
/// <see cref="NamedValue.Longest"/> characters is looked at, by Foundry's own expressions, never by a pattern of a
/// contract.
/// </summary>
/// <remarks>
/// The Java expressions are written in .NET's syntax with Java's meaning: <c>\b</c> and <c>\s</c> are ASCII (JDK 19+),
/// and a Java <c>(?i)</c> folds ASCII letters only, where .NET's folds Unicode (the Kelvin sign is a <c>k</c>): the
/// case-insensitive shapes run in lower case on a copy of the text whose ASCII letters only are lowered, which keeps
/// every index, and the value is read from the text itself.
/// </remarks>
internal static partial class SecretShapes
{
    private const string Boundary = "(?:(?<=[A-Za-z0-9_])(?![A-Za-z0-9_])|(?<![A-Za-z0-9_])(?=[A-Za-z0-9_]))";
    private const string Value = "[^ \\t\\n\\x0B\\f\\r\"',]";

    private static readonly Regex[] CaseSensitive =
    [
        PrivateKey(), GitHubToken(), AwsKey(), SlackToken(), StripeKey(), GoogleKey(), JsonWebToken(),
    ];

    private static readonly Regex[] CaseInsensitive = [Authorization(), Password(), ClientSecret(), ApiKey()];

    /// <summary>Whether the text holds a secret that is not a placeholder.</summary>
    internal static bool Shown(string text)
    {
        string lowered = AsciiCase.Lowered(text);
        return CaseSensitive.Any(shape => Revealed(shape, text, text))
            || CaseInsensitive.Any(shape => Revealed(shape, lowered, text));
    }

    private static bool Revealed(Regex shape, string searched, string text) =>
        shape.Matches(searched).Select(match => match.Groups["value"])
            .Any(value => !Placeholder().IsMatch(AsciiCase.Lowered(text.Substring(value.Index, value.Length))));

    [GeneratedRegex("(?<value>-----BEGIN [A-Z ]*PRIVATE KEY-----)", RegexOptions.CultureInvariant)]
    private static partial Regex PrivateKey();

    [GeneratedRegex(Boundary + "(?<value>gh[pousr]_[A-Za-z0-9]{36,}|github_pat_[A-Za-z0-9_]{22,})", RegexOptions.CultureInvariant)]
    private static partial Regex GitHubToken();

    [GeneratedRegex(Boundary + "(?<value>(?:AKIA|ASIA)[0-9A-Z]{16})" + Boundary, RegexOptions.CultureInvariant)]
    private static partial Regex AwsKey();

    [GeneratedRegex(Boundary + "(?<value>xox[abposr]-[A-Za-z0-9-]{10,})", RegexOptions.CultureInvariant)]
    private static partial Regex SlackToken();

    [GeneratedRegex(Boundary + "(?<value>[rs]k_live_[0-9A-Za-z]{16,})", RegexOptions.CultureInvariant)]
    private static partial Regex StripeKey();

    [GeneratedRegex(Boundary + "(?<value>AIza[0-9A-Za-z_-]{35})", RegexOptions.CultureInvariant)]
    private static partial Regex GoogleKey();

    [GeneratedRegex(Boundary + "(?<value>eyJ[A-Za-z0-9_-]{8,}\\.eyJ[A-Za-z0-9_-]{8,}\\.[A-Za-z0-9_-]{8,})", RegexOptions.CultureInvariant)]
    private static partial Regex JsonWebToken();

    [GeneratedRegex(Boundary + "authorization[\"']?[ \\t]*[:=][ \\t]*[\"']?(?:(?:bearer|basic|token|digest)[ \\t]+)?(?<value>" + Value + "+)", RegexOptions.CultureInvariant)]
    private static partial Regex Authorization();

    [GeneratedRegex("(?:password|passwd|pwd)[\"']?[ \\t]*[:=][ \\t]*[\"']?(?!(?:true|false|null)(?!" + Value + "))(?<value>" + Value + "+)", RegexOptions.CultureInvariant)]
    private static partial Regex Password();

    [GeneratedRegex("client[_-]?secret[\"']?[ \\t]*[:=][ \\t]*[\"']?(?<value>[0-9a-f]{32,})" + Boundary, RegexOptions.CultureInvariant)]
    private static partial Regex ClientSecret();

    [GeneratedRegex(Boundary + "x-api-key[\"']?[ \\t]*[:=][ \\t]*[\"']?(?<value>[0-9a-f]{32,})" + Boundary, RegexOptions.CultureInvariant)]
    private static partial Regex ApiKey();

    /// <summary>Java <c>matches()</c>: the whole value, in lower case.</summary>
    [GeneratedRegex("^(?:<[^>]*>|\\$\\{[^}]*}|\\{\\{[^}]*}}|\\*+|x{3,}|\\.{3}|changeme|change-me|placeholder|redacted|example)\\z", RegexOptions.CultureInvariant)]
    private static partial Regex Placeholder();
}
