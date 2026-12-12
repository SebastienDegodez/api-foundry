namespace Foundry.Domain.Catalogue;

/// <summary>A change of an operation: where it sits and what changed.</summary>
public sealed record ChangeSite(ChangePlace Place, ChangeFacet Facet);
