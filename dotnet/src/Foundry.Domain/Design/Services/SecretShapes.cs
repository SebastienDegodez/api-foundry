using System.Text.RegularExpressions;

namespace Foundry.Domain.Design;

/// <summary>
/// The shapes of a secret, those the delivery checks look for (E1.10): keys and tokens told by their shape, and
/// credentials written as a key and its value, on one line (<c>[ \t]*</c>, never across lines). A placeholder
/// (<c>&lt;token&gt;</c>, <c>${PASSWORD}</c>, <c>{{token}}</c>, <c>****</c>) is none. Only a text of at most
/// <c>NamedValue.LONGEST</c> characters is looked at, by Foundry's own expressions, never by a pattern of a contract.
/// </summary>
internal static partial class SecretShapes
{
    /// <summary>The group of a shape that holds the secret.</summary>
    private const string Value = "value";

    private static readonly Regex[] Shapes =
    [
        PrivateKey(), GithubToken(), AwsAccessKey(), SlackToken(), StripeKey(), GoogleApiKey(), JsonWebToken(),
        Authorization(), Password(), ClientSecret(), ApiKey(),
    ];

    /// <summary>Whether the text holds a secret that is not a placeholder.</summary>
    internal static bool Shown(string text) =>
        Shapes.Any(shape => shape.Matches(text).Select(match => match.Groups[Value].Value).Any(value => !Placeholder().IsMatch(value)));

    // ECMAScript: \b, \w and \s are ASCII, so a secret glued to a letter such as é or the Kelvin sign is still found.

    /// <summary>Matched as a whole.</summary>
    [GeneratedRegex(@"\A(?:(?i)<[^>]*>|\$\{[^}]*}|\{\{[^}]*}}|\*+|x{3,}|\.{3}|changeme|change-me|placeholder|redacted|example)\z", RegexOptions.ECMAScript | RegexOptions.CultureInvariant)]
    private static partial Regex Placeholder();

    [GeneratedRegex(@"(?<value>-----BEGIN [A-Z ]*PRIVATE KEY-----)", RegexOptions.ECMAScript | RegexOptions.CultureInvariant)]
    private static partial Regex PrivateKey();

    [GeneratedRegex(@"\b(?<value>gh[pousr]_[A-Za-z0-9]{36,}|github_pat_[A-Za-z0-9_]{22,})", RegexOptions.ECMAScript | RegexOptions.CultureInvariant)]
    private static partial Regex GithubToken();

    [GeneratedRegex(@"\b(?<value>(?:AKIA|ASIA)[0-9A-Z]{16})\b", RegexOptions.ECMAScript | RegexOptions.CultureInvariant)]
    private static partial Regex AwsAccessKey();

    [GeneratedRegex(@"\b(?<value>xox[abposr]-[A-Za-z0-9-]{10,})", RegexOptions.ECMAScript | RegexOptions.CultureInvariant)]
    private static partial Regex SlackToken();

    [GeneratedRegex(@"\b(?<value>[rs]k_live_[0-9A-Za-z]{16,})", RegexOptions.ECMAScript | RegexOptions.CultureInvariant)]
    private static partial Regex StripeKey();

    [GeneratedRegex(@"\b(?<value>AIza[0-9A-Za-z_-]{35})", RegexOptions.ECMAScript | RegexOptions.CultureInvariant)]
    private static partial Regex GoogleApiKey();

    [GeneratedRegex(@"\b(?<value>eyJ[A-Za-z0-9_-]{8,}\.eyJ[A-Za-z0-9_-]{8,}\.[A-Za-z0-9_-]{8,})", RegexOptions.ECMAScript | RegexOptions.CultureInvariant)]
    private static partial Regex JsonWebToken();

    [GeneratedRegex("""(?i)\bauthorization["']?[ \t]*[:=][ \t]*["']?(?:(?:bearer|basic|token|digest)[ \t]+)?(?<value>[^\s"',]+)""", RegexOptions.ECMAScript | RegexOptions.CultureInvariant)]
    private static partial Regex Authorization();

    [GeneratedRegex("""(?i)(?:password|passwd|pwd)["']?[ \t]*[:=][ \t]*["']?(?!(?:true|false|null)(?![^\s"',]))(?<value>[^\s"',]+)""", RegexOptions.ECMAScript | RegexOptions.CultureInvariant)]
    private static partial Regex Password();

    [GeneratedRegex("""(?i)client[_-]?secret["']?[ \t]*[:=][ \t]*["']?(?<value>[0-9a-f]{32,})\b""", RegexOptions.ECMAScript | RegexOptions.CultureInvariant)]
    private static partial Regex ClientSecret();

    [GeneratedRegex("""(?i)\bx-api-key["']?[ \t]*[:=][ \t]*["']?(?<value>[0-9a-f]{32,})\b""", RegexOptions.ECMAScript | RegexOptions.CultureInvariant)]
    private static partial Regex ApiKey();
}
