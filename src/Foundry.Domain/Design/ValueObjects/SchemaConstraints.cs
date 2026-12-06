using System.Text.RegularExpressions;
using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>
/// What a contract declares about a field's values: its numeric range, and the constraints on its text, length range
/// and pattern, kept as written. The catalogue algorithms read them (E1.12); the declared errors violate the pattern
/// (E1.17); the generators respect them (§9, story #16).
/// </summary>
public sealed record SchemaConstraints(NumericRange Range, TextConstraints Text)
{
    public SchemaConstraints(NumericRange range, LengthRange length, string? pattern)
        : this(range, new TextConstraints(length, pattern))
    {
    }

    /// <summary>Constraints without length range.</summary>
    public SchemaConstraints(NumericRange range, string? pattern)
        : this(range, LengthRange.None(), pattern)
    {
    }

    public LengthRange Length => Text.Length;

    public string? Pattern => Text.Pattern;

    public static SchemaConstraints None() => new(NumericRange.None(), LengthRange.None(), null);

    /// <summary>Only a pattern, kept as written.</summary>
    public static SchemaConstraints OfPattern(string? pattern) => new(NumericRange.None(), LengthRange.None(), pattern);

    /// <summary>The pattern compiled; none when absent or unreadable.</summary>
    internal UserPattern? CompiledPattern() => Text.CompiledPattern();

    /// <summary>The violation of its pattern, when a candidate escapes it; none without a readable pattern (E1.17).</summary>
    internal IEnumerable<ConstraintViolation> Violations(FieldPath field) => Text.Violations(field);
}
