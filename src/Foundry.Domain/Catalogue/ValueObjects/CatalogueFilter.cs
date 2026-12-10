namespace Foundry.Domain.Catalogue;

/// <summary>
/// The filter of the catalogue a person chooses (FR-101): its scope and its protocol, none for every protocol; the two
/// add up.
/// </summary>
public sealed record CatalogueFilter(CatalogueScope Scope, ApiProtocol? Protocol);
