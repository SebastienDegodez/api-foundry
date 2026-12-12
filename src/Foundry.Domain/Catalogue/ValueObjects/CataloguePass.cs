namespace Foundry.Domain.Catalogue;

/// <summary>A pass of the projection (FR-101, FR-301): when it ran, and the comparisons of the proposed versions it kept.</summary>
public sealed record CataloguePass(DateTimeOffset At, VersionComparisons Comparisons);
