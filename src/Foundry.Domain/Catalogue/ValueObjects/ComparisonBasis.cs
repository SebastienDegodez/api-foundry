namespace Foundry.Domain.Catalogue;

/// <summary>What a comparison compared (FR-301): the two versions, and the prints of their shapes.</summary>
public sealed record ComparisonBasis(ComparedVersions Versions, ComparisonPrint Print);
