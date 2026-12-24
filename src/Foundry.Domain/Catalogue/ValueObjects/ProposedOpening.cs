using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Catalogue;

/// <summary>
/// An opening the import of a partner company proposes (FR-601): the API, and the teams that owned it when it was proposed, the
/// only ones it is proposed to.
/// </summary>
public sealed record ProposedOpening(ApiName Api, ApiOwner Owner)
{
    /// <summary>Whether it is still about this entry: the API of this name, still owned by one of the teams it was proposed to.</summary>
    public bool IsOf(CatalogueEntry entry) => entry.Name() == Api && entry.OwnerTeamAmong(Owner.Teams) is not null;
}
