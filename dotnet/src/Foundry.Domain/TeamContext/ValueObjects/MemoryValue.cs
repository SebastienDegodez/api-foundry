using System.Diagnostics.CodeAnalysis;
using System.Text.RegularExpressions;
using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.TeamContext;

/// <summary>
/// A value a team learned (E4.2), as text: <c>CUS-20931</c>. Learned from what a person wrote in place of a proposed value:
/// a JSON string without its quotes, a number or a boolean as written, a text that is not JSON as typed; never an object,
/// an array or <c>null</c>. At most <see cref="Longest"/> characters without control character nor line or paragraph
/// separator. Never a value its sender masked (<c>***</c>, <c>xxxx</c>, <c>REDACTED</c>, <c>[masked]</c>) nor one shaped as
/// a key or token (<c>ghp_…</c>, <c>AKIA…</c>, a JSON web token): such a value is never learned, so it never reaches a
/// repository (§11 Données).
/// </summary>
public sealed partial record MemoryValue
{
    internal const int Longest = 128;

    public MemoryValue(string text)
    {
        Text = Fits(text) ? text : throw new ArgumentException("A memory value has 1 to " + Longest + " characters, none a control one", nameof(text));
    }

    /// <summary>The value as text.</summary>
    public string Text { get; }

    /// <summary>The value of this text; none for a text out of bounds.</summary>
    public static MemoryValue? Named(string? text) => Fits(text) ? new MemoryValue(text) : null;

    /// <summary>The value a correction written as this JSON text teaches; none for a structure, <c>null</c>, a text out of bounds, a masked or a secret value.</summary>
    public static MemoryValue? Corrected(string? json)
    {
        var value = json is null || Structure().IsMatch(json) ? null : Named(Unquoted(json));
        return value is not null && value.IsSafe() ? value : null;
    }

    /// <summary>Whether it may leave Foundry: neither masked nor shaped as a key or token.</summary>
    public bool IsSafe() => !Masked().IsMatch(Text) && !Secret().IsMatch(Text);

    /// <summary>The value as one YAML list item: plain when YAML reads it back as the same text, else between double quotes.</summary>
    public string YamlItem() =>
        Plain().IsMatch(Text) ? Text : "\"" + Text.Replace("\\", "\\\\", StringComparison.Ordinal).Replace("\"", "\\\"", StringComparison.Ordinal) + "\"";

    /// <summary>
    /// A JSON string without its quotes and with its escaped quote, backslash or slash; any other text as written, a string
    /// with another escape kept quoted and so learned as typed.
    /// </summary>
    private static string Unquoted(string json) =>
        Quoted().IsMatch(json) ? Escaped().Replace(json[1..^1], "$1") : json;

    private static bool Fits([NotNullWhen(true)] string? text) => text is not null && !PlainText.IsBlank(text) && text.Length <= Longest && !Control().IsMatch(text);

    [GeneratedRegex(@"\A\s*(?:[\[{].*|null\s*)\z", RegexOptions.Singleline | RegexOptions.CultureInvariant)]
    private static partial Regex Structure();

    [GeneratedRegex(@"\A""((?:[^""\\]|\\[""\\/])*)""\z", RegexOptions.CultureInvariant)]
    private static partial Regex Quoted();

    [GeneratedRegex(@"\\([""\\/])", RegexOptions.CultureInvariant)]
    private static partial Regex Escaped();

    [GeneratedRegex(@"[\p{Cc}\p{Zl}\p{Zp}]", RegexOptions.CultureInvariant)]
    private static partial Regex Control();

    [GeneratedRegex(@"\A(?:(?=.*[*•#])[*•xX#]{3,}|[xX]{4,}|[\[<({]?(?:redacted|masked|hidden|removed|filtered)[\]>)}]?)\z", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Masked();

    /// <summary>A key or token told by its shape; <c>\b</c> is ASCII (ECMAScript), so a token glued to <c>é</c> is found.</summary>
    [GeneratedRegex(
        @"-----BEGIN [A-Z ]*PRIVATE KEY-----"
        + @"|\bgh[pousr]_[A-Za-z0-9]{36,}|\bgithub_pat_[A-Za-z0-9_]{22,}|\b(?:AKIA|ASIA)[0-9A-Z]{16}\b"
        + @"|\bxox[abposr]-[A-Za-z0-9-]{10,}|\b[rs]k_live_[0-9A-Za-z]{16,}|\bAIza[0-9A-Za-z_-]{35}"
        + @"|\beyJ[A-Za-z0-9_-]{8,}\.eyJ[A-Za-z0-9_-]{8,}\.[A-Za-z0-9_-]{8,}",
        RegexOptions.ECMAScript | RegexOptions.CultureInvariant)]
    private static partial Regex Secret();

    /// <summary>A plain YAML scalar read back as the same text: a name that is no YAML keyword, or a JSON number.</summary>
    [GeneratedRegex(
        @"\A(?:(?!(?i:y|n|yes|no|true|false|on|off|null)\z)[A-Za-z][A-Za-z0-9._@+/-]*|-?(?:0|[1-9][0-9]*)(?:\.[0-9]+)?)\z",
        RegexOptions.CultureInvariant)]
    private static partial Regex Plain();
}
