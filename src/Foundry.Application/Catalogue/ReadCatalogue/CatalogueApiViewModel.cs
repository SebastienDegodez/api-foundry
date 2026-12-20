using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>
/// An API of the catalogue: its name and version as Microcks names them, its owner (teams, common or unknown), its
/// protocol and when Microcks imported it (none when Microcks gives no date); and the dated summary of its audit, never its
/// detail (EP-001-S03); for an API without contract, deduced from traffic, the dated review of its proposed contract, none
/// for an API with a contract (EP-001-S15); and its dated contract / traffic divergences, never a value of the traffic
/// (EP-001-S10).
/// </summary>
public sealed record CatalogueApiViewModel(ApiIdentity Api, ApiOwner Owner, string Protocol, DateTimeOffset? ImportedAt, CatalogueAuditViewModel Audit)
{
    /// <summary>What the contract says of the API, as written, never interpreted; none when it says nothing (EP-001-S18, FR-102).</summary>
    public string? Description { get; init; }

    /// <summary>The dated review of its proposed contract when the API has no contract; none otherwise.</summary>
    public CatalogueProposalViewModel? Proposal { get; init; }

    /// <summary>Its contract / traffic divergences, aged at the reading; all none when no traffic was observed.</summary>
    public CatalogueDivergencesViewModel Divergences { get; init; } = CatalogueDivergencesViewModel.NotObserved;

    /// <summary>
    /// Whether a version proposed of the API breaks a consumer, open or merged and kept until the next comparison: its card
    /// says « changement cassant » (EP-001-S21, FR-301).
    /// </summary>
    public bool Breaking { get; init; }

    /// <summary>Its examples reviewed and delivered, counted and dated by the last of them (FR-102, FR-104).</summary>
    public CatalogueExamplesViewModel Examples { get; init; } = CatalogueExamplesViewModel.None;
}
