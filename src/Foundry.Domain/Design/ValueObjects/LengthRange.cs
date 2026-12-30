namespace Foundry.Domain.Design;

/// <summary>The declared minLength and maxLength of a string, each optional.</summary>
public sealed record LengthRange(int? Minimum, int? Maximum)
{
    /// <summary>The longest text designed: one beyond has no place in an example a person reads, and could not be held.</summary>
    internal const int Longest = 100_000;

    public static LengthRange None() => new(null, null);

    /// <summary>
    /// Strings of each declared length (valid) and of one character more outside it (invalid); none shorter than
    /// nothing, nor longer than <see cref="Longest"/>. A length below nothing, which no text has, bounds nothing.
    /// </summary>
    internal IReadOnlyList<DesignedValue> BoundaryValues() =>
    [
        .. Minimum is { } least && IsDesigned(least) ? AroundMinimum(least) : [],
        .. Maximum is { } most && IsDesigned(most) ? (DesignedValue[])[OfLength(most, true), OfLength(most + 1, false)] : [],
    ];

    /// <summary>Whether one of its lengths is beyond <see cref="Longest"/>: no text is designed for it.</summary>
    internal bool IsBeyondReach() => Minimum > Longest || Maximum > Longest;

    /// <summary>Whether a text of that length is within the range.</summary>
    internal bool Admits(int length) => (Minimum is not { } least || length >= least) && (Maximum is not { } most || length <= most);

    private static bool IsDesigned(int length) => length is >= 0 and <= Longest;

    private static IEnumerable<DesignedValue> AroundMinimum(int length) =>
        length > 0 ? [OfLength(length, true), OfLength(length - 1, false)] : [OfLength(length, true)];

    private static DesignedValue OfLength(int length, bool valid) =>
        new("length " + length, ExampleValue.OfText(new string('a', length)), valid);
}
