using System.Text.RegularExpressions;
using Foundry.Domain.SharedKernel;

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
    private static string Code(this SecretKind kind) => kind switch
    {
        SecretKind.PrivateKey => "private-key",
        SecretKind.GithubToken => "github-token",
        SecretKind.AwsAccessKey => "aws-access-key",
        SecretKind.SlackToken => "slack-token",
        SecretKind.StripeKey => "stripe-key",
        SecretKind.GoogleApiKey => "google-api-key",
        SecretKind.JsonWebToken => "json-web-token",
        SecretKind.Authorization => "authorization",
        SecretKind.Password => "password",
        SecretKind.ClientSecret => "client-secret",
        SecretKind.ApiKey => "api-key",
        _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, null),
    };

    internal static bool IsIn(this SecretKind kind, ScannedText text)
    {
        return Regex.Matches(text.Text.Value, kind.Pattern(), RegexOptions.CultureInvariant, TextPatterns.MatchTimeout)
            .Any(match => !Placeholder.IsMatch(match.Groups["value"].Value));
    }

    internal static CheckFinding FoundIn(this SecretKind kind, ScannedText text)
    {
        return new CheckFinding(FindingReason.SecretFound, text.Path.Value, kind.Code());
    }

    internal static CheckFinding FoundInExample(this SecretKind kind, ScannedText text)
    {
        if (kind is SecretKind.Authorization or SecretKind.Password or SecretKind.ClientSecret or SecretKind.ApiKey)
        {
            return new CheckFinding(FindingReason.SecretSuspected, text.Path.Value, kind.Code());
        }

        return kind.FoundIn(text);
    }

    /// <summary>A word boundary between ASCII word characters only.</summary>
    /// <remarks>.NET's <c>\b</c> counts accented letters as word characters, so a key glued to one
    /// (<c>cléAKIA…</c>) would escape detection; a secret scanner errs on the side of finding it.</remarks>
    private const string AsciiBoundary =
        "(?:(?<=[A-Za-z0-9_])(?![A-Za-z0-9_])|(?<![A-Za-z0-9_])(?=[A-Za-z0-9_]))";

    /// <summary>Matched as a whole.</summary>
    [GeneratedRegex(@"\A(?:(?i)<[^>]*>|\$\{[^}]*}|\{\{[^}]*}}|\*+|x{3,}|\.{3}|changeme|change-me|placeholder|redacted|example)\z", RegexOptions.CultureInvariant)]
    private static partial Regex Placeholder { get; }

    /// <summary>The pattern of the kind, <c>\b</c> read as an ASCII boundary.</summary>
    /// <remarks>Read when asked, so the regex is built on first use and kept in .NET's regex cache: the shapes are
    /// written in the dialect of <c>Design.SecretShapes</c>, which a test pins literal by literal, and the rewritten
    /// boundary is no compile-time constant a generated regex could take.</remarks>
    private static string Pattern(this SecretKind kind) =>
        kind.Shape().Replace(@"\b", AsciiBoundary, StringComparison.Ordinal);

    /// <summary>A pattern of .NET's dialect; <c>value</c> names the text that is the secret.</summary>
    private static string Shape(this SecretKind kind) => kind switch
    {
        SecretKind.PrivateKey => """(?<value>-----BEGIN [A-Z ]*PRIVATE KEY-----)""",
        SecretKind.GithubToken => """\b(?<value>gh[pousr]_[A-Za-z0-9]{36,}|github_pat_[A-Za-z0-9_]{22,})""",
        SecretKind.AwsAccessKey => """\b(?<value>(?:AKIA|ASIA)[0-9A-Z]{16})\b""",
        SecretKind.SlackToken => """\b(?<value>xox[abposr]-[A-Za-z0-9-]{10,})""",
        SecretKind.StripeKey => """\b(?<value>[rs]k_live_[0-9A-Za-z]{16,})""",
        SecretKind.GoogleApiKey => """\b(?<value>AIza[0-9A-Za-z_-]{35})""",
        SecretKind.JsonWebToken => """\b(?<value>eyJ[A-Za-z0-9_-]{8,}\.eyJ[A-Za-z0-9_-]{8,}\.[A-Za-z0-9_-]{8,})""",
        SecretKind.Authorization => """(?i)\bauthorization["']?[ \t]*[:=][ \t]*["']?(?:(?:bearer|basic|token|digest)[ \t]+)?(?<value>[^\s"',]+)""",
        SecretKind.Password => """(?i)(?:password|passwd|pwd)["']?[ \t]*[:=][ \t]*["']?(?!(?:true|false|null)(?![^\s"',]))(?<value>[^\s"',]+)""",
        SecretKind.ClientSecret => """(?i)client[_-]?secret["']?[ \t]*[:=][ \t]*["']?(?<value>[0-9a-f]{32,})\b""",
        SecretKind.ApiKey => """(?i)\bx-api-key["']?[ \t]*[:=][ \t]*["']?(?<value>[0-9a-f]{32,})\b""",
        _ => throw new KeyNotFoundException(kind.ToString()),
    };
}
