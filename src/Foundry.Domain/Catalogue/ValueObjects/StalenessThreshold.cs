namespace Foundry.Domain.Catalogue;

/// <summary>
/// The staleness threshold of the instance (NFR-03): how long after its last verification a page of the catalogue stays
/// fresh.
/// </summary>
public sealed record StalenessThreshold(TimeSpan Duration);
