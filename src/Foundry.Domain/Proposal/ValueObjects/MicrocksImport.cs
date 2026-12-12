namespace Foundry.Domain.Proposal;

/// <summary>
/// Where a delivered example stands in Microcks (FR-104): not imported; imported, with or without a last test; or not yet
/// imported in a later version of its API that Microcks holds (Q1 of EP-001-S12).
/// </summary>
public enum MicrocksImport
{
    NotImported,
    Imported,
    NotYetInLaterVersion,
}
