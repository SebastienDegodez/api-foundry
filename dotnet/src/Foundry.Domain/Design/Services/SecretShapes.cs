using System.Text.RegularExpressions;
using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>
/// The shapes of a secret, those the delivery checks look for (E1.10): keys and tokens told by their shape, and
/// credentials written as a key and its value, on one line (<c>[ \t]*</c>, never across lines). A placeholder
/// (<c>&lt;token&gt;</c>, <c>${PASSWORD}</c>, <c>{{token}}</c>, <c>****</c>) is none. Only a text of at most
/// <c>NamedValue.LONGEST</c> characters is looked at, by Foundry's own expressions, never by a pattern of a contract.
/// </summary>
internal static class SecretShapes
{
    /// <summary>Matched as a whole, as Java's <c>matches()</c>.</summary>
    private static readonly Regex Placeholder = Shape(
        @"\A(?:(?i)<[^>]*>|\$\{[^}]*}|\{\{[^}]*}}|\*+|x{3,}|\.{3}|changeme|change-me|placeholder|redacted|example)\z");

    private static readonly Regex[] Shapes =
    [
        Shape("""(?<value>-----BEGIN [A-Z ]*PRIVATE KEY-----)"""),
        Shape("""\b(?<value>gh[pousr]_[A-Za-z0-9]{36,}|github_pat_[A-Za-z0-9_]{22,})"""),
        Shape("""\b(?<value>(?:AKIA|ASIA)[0-9A-Z]{16})\b"""),
        Shape("""\b(?<value>xox[abposr]-[A-Za-z0-9-]{10,})"""),
        Shape("""\b(?<value>[rs]k_live_[0-9A-Za-z]{16,})"""),
        Shape("""\b(?<value>AIza[0-9A-Za-z_-]{35})"""),
        Shape("""\b(?<value>eyJ[A-Za-z0-9_-]{8,}\.eyJ[A-Za-z0-9_-]{8,}\.[A-Za-z0-9_-]{8,})"""),
        Shape("""(?i)\bauthorization["']?[ \t]*[:=][ \t]*["']?(?:(?:bearer|basic|token|digest)[ \t]+)?(?<value>[^\s"',]+)"""),
        Shape("""(?i)(?:password|passwd|pwd)["']?[ \t]*[:=][ \t]*["']?(?!(?:true|false|null)(?![^\s"',]))(?<value>[^\s"',]+)"""),
        Shape("""(?i)client[_-]?secret["']?[ \t]*[:=][ \t]*["']?(?<value>[0-9a-f]{32,})\b"""),
        Shape("""(?i)\bx-api-key["']?[ \t]*[:=][ \t]*["']?(?<value>[0-9a-f]{32,})\b"""),
    ];

    /// <summary>
    /// Whether the text holds a secret that is not a placeholder. The translation numbers Java's named groups, and
    /// <c>value</c> is the only group of each shape, so it is group 1.
    /// </summary>
    internal static bool Shown(string text) =>
        Shapes.Any(shape => shape.Matches(text).Select(match => match.Groups[1].Value).Any(value => !Placeholder.IsMatch(value)));

    /// <summary>
    /// Read in Java's dialect (<see cref="JavaPatternTranslation"/>): <c>(?i)</c> folds ASCII letters only, <c>\b</c> is
    /// ASCII-only and <c>\s</c> is <c>[ \t\n\x0B\f\r]</c>, where .NET's fold the Kelvin sign and are Unicode.
    /// </summary>
    private static Regex Shape(string pattern) => new(JavaPatternTranslation.Of(pattern), RegexOptions.CultureInvariant);
}
