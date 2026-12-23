namespace Foundry.Domain.Catalogue;

/// <summary>When a pass of the projection ran, and the versions the passes saw in force until then (FR-101, FR-405).</summary>
public sealed record CatalogueTimeline(DateTimeOffset At, VersionsInForce InForce);
