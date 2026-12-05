namespace Foundry.Domain.Design;

/// <summary>
/// What a call tells of its class (E2.16): its key, and the value it gave each field its contract declares, whose notes
/// <c>OutsideContract</c> its candidate carries and whose changes its class follows (E2.14).
/// </summary>
internal sealed record CaseReading(CaseKey Key, FieldReadings Readings)
{
    /// <summary>The notes of the fields whose value the contract does not allow.</summary>
    internal ValueTraces Outside() => new([], Readings.Outside());
}
