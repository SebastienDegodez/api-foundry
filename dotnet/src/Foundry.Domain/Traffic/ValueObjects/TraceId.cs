using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Traffic;

/// <summary>
/// The trace id of the span an exchange was read from (E2.9): 32 lower-case hexadecimal characters, not all zero,
/// OpenTelemetry's invalid trace id. It points a person to the trace that proves a divergence. Untrusted text (§11
/// Données): any other value reads as absent, never cut nor completed.
/// </summary>
public sealed record TraceId
{
    /// <summary>The reason given when the value is no trace id.</summary>
    public const string NotATraceId = "trace-id-is-32-lower-case-hexadecimal-characters-not-all-zero";

    private const int Length = 32;
    private static readonly string Invalid = new('0', Length);

    public TraceId(string value)
    {
        Value = IsTraceId(value) ? value : throw new ArgumentException(NotATraceId, nameof(value));
    }

    public string Value { get; }

    /// <summary>The trace id of that text, any case, none when it is not one: at most 32 characters are ever looked at.</summary>
    public static TraceId? Read(string text) =>
        PlainText.Strip(text) is { Length: Length } candidate && IsTraceId(PlainText.LowerCaseRoot(candidate))
            ? new TraceId(PlainText.LowerCaseRoot(candidate))
            : null;

    private static bool IsTraceId(string value) =>
        value.Length == Length && value.All(IsHexadecimal) && !string.Equals(value, Invalid, StringComparison.Ordinal);

    private static bool IsHexadecimal(char character) => char.IsAsciiDigit(character) || character is >= 'a' and <= 'f';
}
