using Foundry.Application.Shared;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>
/// Handles <see cref="ReadCatalogueQuery"/>: the internal view of the catalogue the last pass wrote, the entries its
/// filter keeps, dated by that pass as seen at the clock of the instance and stale beyond the staleness threshold of the
/// instance; empty, undated and never stale before the first one; and the « Changements récents » panel, every comparison
/// kept, the most recent first, whatever the filter (FR-301). The state of the contract chosen keeps the APIs without
/// contract, or those whose proposed contract is in review or accepted, each with the dated review of its proposed contract
/// (EP-001-S15). No team space is asked: the portal reads every API, each
/// with the dated summary of its audit, the only part of the audit the internal view keeps (EP-001-S03), and its contract /
/// traffic divergences as the pass counted them, aged at the clock of the instance; « avec écarts » keeps those with one
/// the team did not accept (EP-001-S10); and how many examples a person reviewed and a merged pull request
/// delivered, dated by the merge of the last of them, never those the team's rule accepted (EP-001-S07). Reading never reads Microcks nor the traffic.
/// « Mes API » are the APIs of the team spaces the user belongs to, read from their rights (<see cref="IUserAuthorization"/>).
/// The answer names these team spaces too, which the owners of « Mes API » would not tell: one may own no API, another team may
/// own an API with one of them (FR-501). The APIs come by name, or by last verification when chosen; the answer counts the APIs listed and their teams, and how
/// many APIs each scope keeps under the protocol and the state chosen (EP-001-S19): the page counts nothing again. The
/// « Fiabilité du catalogue » panel counts the whole catalogue, whatever the filters, once a pass kept it (EP-001-S20). A card
/// says whether a version proposed of its API breaks a consumer, and the « Changements récents » panel says what each version
/// proposed changes and lists the divergences no team accepted, the most recently seen first, whatever the filters (EP-001-S21).
/// An API no team owns gives its name, its protocol, its version and its import date alone, whatever the filters (A4.2).
/// The internal catalogue is read by an internal person alone: an identity of a partner company is refused, whatever groups
/// it carries (<see cref="IUserAuthorization.RequireInternalUser"/>, by <see cref="SeenCatalogue"/>, FR-603, NFR-07).
/// </summary>
public sealed class ReadCatalogueUseCase
{
    private readonly IKeptCatalogueGateway store;
    private readonly IKeptApiOperationsGateway operations;
    private readonly StalenessThreshold threshold;
    private readonly TimeProvider clock;
    private readonly IUserAuthorization authorization;

    public ReadCatalogueUseCase(IKeptCatalogueGateway store, IKeptApiOperationsGateway operations, StalenessThreshold threshold, TimeProvider clock, IUserAuthorization authorization)
    {
        this.store = store;
        this.operations = operations;
        this.threshold = threshold;
        this.clock = clock;
        this.authorization = authorization;
    }

    public async Task<CatalogueViewModel> HandleAsync(ReadCatalogueQuery query, CancellationToken cancellationToken)
    {
        var catalogue = await SeenCatalogue.ReadAsync(store, authorization, cancellationToken);
        var now = clock.GetUtcNow();
        var verification = catalogue?.VerificationAt(now) ?? CatalogueVerification.None;
        var mine = CatalogueScope.Mine(authorization.TeamSpaces());
        var underOtherFilters = (catalogue?.Entries ?? CatalogueEntries.None).KeptBy(new CatalogueFilter(CatalogueScope.All, query.Protocol)).KeptBy(query.State ?? ContractState.Any);
        var listed = underOtherFilters.KeptBy(new CatalogueFilter(ScopeOf(query.Scope, mine), null)).OrderedBy(OrderOf(query.Order));
        var kept = listed.ToList();
        var comparisons = catalogue?.Comparisons ?? VersionComparisons.None;
        var descriptions = await DescriptionsOfAsync(kept.Where(entry => !entry.Import.Owner.IsCommon()), cancellationToken);
        return new(kept.Select(entry => new CatalogueApiViewModel(
            entry.Api.Identity, entry.Import.Owner, entry.Api.Protocol.Name, entry.Import.Date.At, CatalogueAuditViewModel.Of(entry.Audit))
        {
            Description = descriptions.GetValueOrDefault(entry.Api.Identity),
            Proposal = CatalogueProposalViewModel.Of(entry.Proposal),
            Divergences = CatalogueDivergencesViewModel.Of(entry.Divergences, now),
            Examples = CatalogueExamplesViewModel.Of(entry.Examples),
            Breaking = comparisons.Break(entry.Api.Identity.Name),
        }))
        {
            VerifiedAt = verification.At,
            Age = verification.Age,
            Stale = verification.IsStaleUnder(threshold),
            Protocols = ApiProtocols.Known,
            RecentChanges = [.. comparisons.Select(RecentChangeViewModel.Of)],
            RecentDivergences = [.. (catalogue?.Entries ?? CatalogueEntries.None).RecentDivergences(RecentDivergenceViewModel.Most).Select(RecentDivergenceViewModel.Of)],
            MyTeams = authorization.TeamSpaces(),
            Counts = CatalogueCountsViewModel.Of(listed, underOtherFilters, mine),
            Reliability = catalogue is null ? null : CatalogueReliabilityViewModel.Of(catalogue.Entries),
        };
    }

    /// <summary>The scope chosen, « Mes API » the APIs of the user's team spaces.</summary>
    private static CatalogueScope ScopeOf(CatalogueScopeChoice scope, CatalogueScope mine) => scope switch
    {
        CatalogueScopeChoice.Mine => mine,
        CatalogueScopeChoice.Common => CatalogueScope.Common,
        _ => CatalogueScope.All,
    };

    /// <summary>The order chosen: by name unless by last verification.</summary>
    private static CatalogueOrder OrderOf(CatalogueOrderChoice order) =>
        order == CatalogueOrderChoice.LastVerification ? CatalogueOrder.ByLastVerification : CatalogueOrder.ByName;

    /// <summary>What each API's contract says of it (EP-001-S18), read in what the last pass kept of its operations; an API whose operations were not kept says nothing.</summary>
    private async Task<Dictionary<ApiIdentity, string>> DescriptionsOfAsync(IEnumerable<CatalogueEntry> entries, CancellationToken cancellationToken)
    {
        Dictionary<ApiIdentity, string> described = [];
        foreach (var entry in entries)
        {
            if ((await operations.ReadAsync(entry.Api.Identity, cancellationToken))?.Description is { } description)
            {
                described[entry.Api.Identity] = description;
            }
        }

        return described;
    }
}
