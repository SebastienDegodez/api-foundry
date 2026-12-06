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
internal static class SecretKinds
{
    private static readonly Regex Placeholder = Pattern(
        @"\A(?:(?i)<[^>]*>|\$\{[^}]*}|\{\{[^}]*}}|\*+|x{3,}|\.{3}|changeme|change-me|placeholder|redacted|example)\z");

    private static readonly Dictionary<SecretKind, (string Code, Regex Pattern)> Definitions =
        new()
        {
            [SecretKind.PrivateKey] = ("private-key", Pattern("""(?<value>-----BEGIN [A-Z ]*PRIVATE KEY-----)""")),
            [SecretKind.GithubToken] = ("github-token",
                Pattern("""\b(?<value>gh[pousr]_[A-Za-z0-9]{36,}|github_pat_[A-Za-z0-9_]{22,})""")),
            [SecretKind.AwsAccessKey] = ("aws-access-key", Pattern("""\b(?<value>(?:AKIA|ASIA)[0-9A-Z]{16})\b""")),
            [SecretKind.SlackToken] = ("slack-token", Pattern("""\b(?<value>xox[abposr]-[A-Za-z0-9-]{10,})""")),
            [SecretKind.StripeKey] = ("stripe-key", Pattern("""\b(?<value>[rs]k_live_[0-9A-Za-z]{16,})""")),
            [SecretKind.GoogleApiKey] = ("google-api-key", Pattern("""\b(?<value>AIza[0-9A-Za-z_-]{35})""")),
            [SecretKind.JsonWebToken] = ("json-web-token",
                Pattern("""\b(?<value>eyJ[A-Za-z0-9_-]{8,}\.eyJ[A-Za-z0-9_-]{8,}\.[A-Za-z0-9_-]{8,})""")),
            [SecretKind.Authorization] = ("authorization",
                Pattern("""(?i)\bauthorization["']?[ \t]*[:=][ \t]*["']?(?:(?:bearer|basic|token|digest)[ \t]+)?(?<value>[^\s"',]+)""")),
            [SecretKind.Password] = ("password",
                Pattern("""(?i)(?:password|passwd|pwd)["']?[ \t]*[:=][ \t]*["']?(?!(?:true|false|null)(?![^\s"',]))(?<value>[^\s"',]+)""")),
            [SecretKind.ClientSecret] = ("client-secret",
                Pattern("""(?i)client[_-]?secret["']?[ \t]*[:=][ \t]*["']?(?<value>[0-9a-f]{32,})\b""")),
            [SecretKind.ApiKey] = ("api-key",
                Pattern("""(?i)\bx-api-key["']?[ \t]*[:=][ \t]*["']?(?<value>[0-9a-f]{32,})\b""")),
        };

    internal static bool IsIn(this SecretKind kind, ScannedText text)
    {
        return Definitions[kind].Pattern.Matches(text.Text.Value)
            .Any(match => !Placeholder.IsMatch(match.Groups["value"].Value));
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

    /// <summary>A word boundary between ASCII word characters only.</summary>
    /// <remarks>.NET's <c>\b</c> counts accented letters as word characters, so a key glued to one
    /// (<c>cléAKIA…</c>) would escape detection; a secret scanner errs on the side of finding it.</remarks>
    private const string AsciiBoundary =
        "(?:(?<=[A-Za-z0-9_])(?![A-Za-z0-9_])|(?<![A-Za-z0-9_])(?=[A-Za-z0-9_]))";

    /// <summary>A pattern of .NET's dialect, <c>\b</c> read as an ASCII boundary; <c>value</c> names the text that is the secret.</summary>
    private static Regex Pattern(string pattern) =>
        new(pattern.Replace(@"\b", AsciiBoundary, StringComparison.Ordinal), RegexOptions.CultureInvariant);
}
