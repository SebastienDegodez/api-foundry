namespace Foundry.Domain.ClientGeneration;

/// <summary>Where a change sits in a contract: its operation, and its part of it (FR-505).</summary>
public sealed record ChangedPlace(MigratedOperation Operation, ChangedPart Part);
