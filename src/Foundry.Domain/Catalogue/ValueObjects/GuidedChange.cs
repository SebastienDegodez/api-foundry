namespace Foundry.Domain.Catalogue;

/// <summary>The breaking change a migration guide is about, and the comparison that found it (FR-304).</summary>
public sealed record GuidedChange(VersionComparison Comparison, NamedChange Change);
