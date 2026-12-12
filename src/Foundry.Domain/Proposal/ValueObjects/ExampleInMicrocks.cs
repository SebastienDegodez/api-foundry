using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Proposal;

/// <summary>
/// What Microcks holds of one delivered example, joined by its API, version, operation and name (FR-104): where it stands
/// (<see cref="ImportState"/>) and its last test, when it is imported and a test replayed it.
/// </summary>
public sealed record ExampleInMicrocks(ImportState Import, LastTest? LastTest)
{
    /// <summary>Microcks does not hold the example: no test.</summary>
    public static ExampleInMicrocks NotImported { get; } = new(new ImportState(MicrocksImport.NotImported, null), null);

    /// <summary>Microcks imported the example; its last test, none when no test replayed it.</summary>
    public static ExampleInMicrocks ImportedWith(LastTest? lastTest) => new(new ImportState(MicrocksImport.Imported, null), lastTest);

    /// <summary>Microcks holds a later version of the API that does not hold the example yet: no test (Q1 of EP-001-S12).</summary>
    public static ExampleInMicrocks NotYetIn(ApiVersion later) => new(new ImportState(MicrocksImport.NotYetInLaterVersion, later), null);
}
