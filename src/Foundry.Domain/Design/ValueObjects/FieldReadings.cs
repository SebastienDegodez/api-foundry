using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>What one call gave each field its contract declares for its operation and status, in contract order (E2.16).</summary>
internal sealed class FieldReadings
{
    private readonly IReadOnlyList<FieldReading> readings;
    private readonly HashSet<ValuePath> required;

    /// <summary>What the call gave each field, and where a body always carries one.</summary>
    internal FieldReadings(IReadOnlyList<FieldReading> readings, IReadOnlySet<ValuePath> required)
    {
        this.readings = [.. readings];
        this.required = new HashSet<ValuePath>(required);
    }

    /// <summary>One partition per field, the class of the call.</summary>
    internal FieldPartitions Partitions() => new(readings.Select(reading => reading.Partition()).ToValueList());

    /// <summary>A note <c>OutsideContract</c> per field whose value is outside.</summary>
    internal ValueList<ValueNote> Outside() => readings.Where(reading => reading.IsOutside() || Missing(reading))
        .Select(reading => reading.Field.OutsideNote()).ToValueList();

    /// <summary>A required property the call's body lacks: outside the contract.</summary>
    private bool Missing(FieldReading reading) => reading.Value is null && required.Contains(reading.Field.Path());

    /// <summary>Each field its contract declares, carried or not, in contract order: the same ones for every call of an operation and status.</summary>
    internal IReadOnlyList<FieldReading> All => readings;

    /// <summary>The fields whose partition is not the one another call of the operation gives.</summary>
    internal IEnumerable<ObservedField> DifferingFrom(FieldReadings other) =>
        readings.Zip(other.readings).Where(pair => pair.First.Partition() != pair.Second.Partition()).Select(pair => pair.First.Field);
}
