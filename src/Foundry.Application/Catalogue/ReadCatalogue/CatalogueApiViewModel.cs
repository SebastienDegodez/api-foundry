using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>
/// An API of the catalogue: its name and version as Microcks names them, its owner (teams, common or unknown), its
/// protocol and when Microcks imported it (none when Microcks gives no date); and the dated summary of its audit, never its
/// detail (EP-001-S03); for an API without contract, deduced from traffic, the dated review of its proposed contract, none
/// for an API with a contract (EP-001-S15).
/// </summary>
public sealed record CatalogueApiViewModel(ApiIdentity Api, ApiOwner Owner, string Protocol, DateTimeOffset? ImportedAt, CatalogueAuditViewModel Audit)
{
    /// <summary>The dated review of its proposed contract when the API has no contract; none otherwise.</summary>
    public CatalogueProposalViewModel? Proposal { get; init; }
}
