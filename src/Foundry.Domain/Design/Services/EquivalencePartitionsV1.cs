using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>
/// <c>equivalence.partitions v1</c> (PRD §8): one representative per partition of a field's values. An enumeration
/// gives its middle value (valid) and a value outside it (invalid); else a supported format gives the field's nominal
/// value (valid) and a fixed malformed value (invalid); else a pattern gives the field's nominal value when it matches
/// (valid) and the first fixed candidate that does not (invalid). Nothing of these, no value.
/// </summary>
public sealed class EquivalencePartitionsV1 : IDesignAlgorithm
{
    private static readonly AlgorithmReference Algorithm = new("equivalence.partitions", 1);

    private static readonly Dictionary<string, string> Malformed = new()
    {
        ["email"] = "not-an-email",
        ["uuid"] = "not-a-uuid",
        ["date"] = "2026-02-30",
        ["date-time"] = "2026-02-30T25:00:00Z",
    };

    private static readonly string[] PatternCandidates = ["-", "0", "a", "A"];

    public AlgorithmReference Reference => Algorithm;

    public IReadOnlyList<DesignedValue> Values(SchemaSpecification field)
    {
        Func<SchemaSpecification, IReadOnlyList<DesignedValue>>[] partitions =
        [
            schema => schema.Enumeration.Partitions(),
            ByFormat,
            ByPattern,
        ];
        return partitions.Select(partition => partition(field)).FirstOrDefault(values => values.Count != 0) ?? [];
    }

    /// <summary>A valid value stands for all the valid ones: another example with one of them covers the partition as well.</summary>
    public bool StandsForItsPartition(DesignedValue value) => value.Valid();

    private static IReadOnlyList<DesignedValue> ByFormat(SchemaSpecification field) =>
        field.Format is { } format && Malformed.TryGetValue(format, out var malformed)
            ? Partitions(field.NominalValue(), ExampleValue.OfText(malformed))
            : [];

    private static IReadOnlyList<DesignedValue> ByPattern(SchemaSpecification field) =>
        field.Constraints.CompiledPattern() is { } pattern
            ? Partitions(
                field.NominalValue() is { } nominal && nominal.IsText() && pattern.Finds(nominal.Text()) ? nominal : null,
                PatternCandidates.Where(candidate => !pattern.Finds(candidate)).Select(ExampleValue.OfText).FirstOrDefault())
            : [];

    private static IReadOnlyList<DesignedValue> Partitions(ExampleValue? representative, ExampleValue? outsider) =>
    [
        .. representative is null ? [] : (DesignedValue[])[DesignedValue.Of(representative, true)],
        .. outsider is null ? [] : (DesignedValue[])[DesignedValue.Of(outsider, false)],
    ];
}
