using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>
/// What a contract declares about a text value: its length range and its pattern, kept as written (E1.12, E1.17).
/// </summary>
public sealed record TextConstraints(LengthRange Length, string? Pattern)
{
    /// <summary>The texts tried, in order, to violate a pattern (E1.17).</summary>
    private static readonly string[] PatternCandidates = ["!", "0", "a", ""];

    /// <summary>The pattern compiled with Java's meaning (<see cref="JavaPattern"/>); none when absent or unreadable.</summary>
    internal JavaPattern? CompiledPattern() => Pattern is null ? null : JavaPattern.Compile(Pattern);

    /// <summary>The violation of its pattern, when a candidate escapes it; none without a readable pattern (E1.17).</summary>
    internal IEnumerable<ConstraintViolation> Violations(FieldPath field)
    {
        if (CompiledPattern() is not { } declared)
        {
            return [];
        }
        return PatternCandidates.Where(candidate => !declared.Finds(candidate)).Take(1)
            .Select(candidate => ConstraintViolation.Replacing(field, Constraint.Pattern, ExampleValue.OfText(candidate)));
    }
}
