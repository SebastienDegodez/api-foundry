namespace Foundry.Domain.Catalogue;

/// <summary>
/// The filter of the catalogue a person chooses (FR-101): its scope and its protocol, none for every protocol; the two
/// add up.
/// </summary>
public sealed record CatalogueFilter(CatalogueScope Scope, ApiProtocol? Protocol)
{
    /// <summary>Whether the entry is in the scope and, when one is chosen, served with the protocol.</summary>
    internal bool Keeps(CatalogueEntry entry) => Scope.Keeps(entry.Owner()) && (Protocol is null || entry.IsServedWith(Protocol));
}
