namespace Foundry.Domain.Design;

/// <summary>The declared minLength and maxLength of a string, each optional.</summary>
public sealed record LengthRange(int? Minimum, int? Maximum)
{
    public static LengthRange None() => new(null, null);

    /// <summary>
    /// Strings of each declared length (valid) and of one character more outside it (invalid); none shorter than
    /// nothing.
    /// </summary>
    internal IReadOnlyList<DesignedValue> BoundaryValues() =>
    [
        .. Minimum is { } least ? AroundMinimum(least) : [],
        .. Maximum is { } most ? (DesignedValue[])[OfLength(most, true), OfLength(most + 1, false)] : [],
    ];

    /// <summary>Whether a text of that length is within the range.</summary>
    internal bool Admits(int length) => (Minimum is not { } least || length >= least) && (Maximum is not { } most || length <= most);

    private static IEnumerable<DesignedValue> AroundMinimum(int length) =>
        length > 0 ? [OfLength(length, true), OfLength(length - 1, false)] : [OfLength(length, true)];

    private static DesignedValue OfLength(int length, bool valid) =>
        new("length " + length, ExampleValue.OfText(new string('a', length)), valid);
}
