using System.Text.RegularExpressions;

namespace Foundry.Domain.Proposal;

/// <summary>
/// The kinds of secret the checks look for (E1.10): keys and tokens recognised by their shape, which fail anywhere;
/// and credentials an example may show (a password, an <c>Authorization</c> header, a long hex <c>client_secret</c>
/// or <c>x-api-key</c>), flagged in an examples file and failing in the pull request text. A password or client
/// secret is found at the end of a longer name too (<c>user_pwd</c>, <c>newPassword</c>,
/// <c>OAUTH_CLIENT_SECRET</c>). A placeholder (<c>&lt;token&gt;</c>, <c>${PASSWORD}</c>, {@code {{token}}},
/// <c>****</c>) is never a secret.
/// </summary>
internal enum SecretKind
{
    PrivateKey,
    GithubToken,
    AwsAccessKey,
    SlackToken,
    StripeKey,
    GoogleApiKey,
    JsonWebToken,
    Authorization,
    Password,
    ClientSecret,
    ApiKey,
}

/// <summary>The patterns, codes and findings of the <see cref="SecretKind"/> values.</summary>
internal static partial class SecretKinds
{
    /// <summary>The group of a pattern that holds the secret.</summary>
    private const string Value = "value";

    private static readonly Dictionary<SecretKind, (string Code, Regex Pattern)> Definitions =
        new()
        {
            [SecretKind.PrivateKey] = ("private-key", PrivateKey()),
            [SecretKind.GithubToken] = ("github-token", GithubToken()),
            [SecretKind.AwsAccessKey] = ("aws-access-key", AwsAccessKey()),
            [SecretKind.SlackToken] = ("slack-token", SlackToken()),
            [SecretKind.StripeKey] = ("stripe-key", StripeKey()),
            [SecretKind.GoogleApiKey] = ("google-api-key", GoogleApiKey()),
            [SecretKind.JsonWebToken] = ("json-web-token", JsonWebToken()),
            [SecretKind.Authorization] = ("authorization", Authorization()),
            [SecretKind.Password] = ("password", Password()),
            [SecretKind.ClientSecret] = ("client-secret", ClientSecret()),
            [SecretKind.ApiKey] = ("api-key", ApiKey()),
        };

    internal static bool IsIn(this SecretKind kind, ScannedText text)
    {
        return Definitions[kind].Pattern.Matches(text.Text.Value)
            .Any(match => !Placeholder().IsMatch(match.Groups[Value].Value));
    }

    internal static CheckFinding FoundIn(this SecretKind kind, ScannedText text)
    {
        return new CheckFinding(FindingReason.SecretFound, text.Path.Value, Definitions[kind].Code);
    }

    internal static CheckFinding FoundInExample(this SecretKind kind, ScannedText text)
    {
        if (kind is SecretKind.Authorization or SecretKind.Password or SecretKind.ClientSecret or SecretKind.ApiKey)
        {
            return new CheckFinding(FindingReason.SecretSuspected, text.Path.Value, Definitions[kind].Code);
        }

        return kind.FoundIn(text);
    }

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
