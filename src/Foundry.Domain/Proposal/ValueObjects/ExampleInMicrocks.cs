namespace Foundry.Domain.Proposal;

/// <summary>
/// What Microcks holds of one delivered example, joined by its API, version, operation and name (FR-104): where it stands
/// (<see cref="ImportState"/>) and its last test, when it is imported and a test replayed it.
/// </summary>
public sealed record ExampleInMicrocks(ImportState Import, LastTest? LastTest);
