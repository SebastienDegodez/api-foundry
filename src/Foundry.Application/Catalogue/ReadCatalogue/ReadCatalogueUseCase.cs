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
        var catalogue = await store.ReadAsync(cancellationToken);
        var now = clock.GetUtcNow();
        var verification = catalogue?.VerificationAt(now) ?? CatalogueVerification.None;
        var kept = (catalogue?.Entries ?? CatalogueEntries.None).KeptBy(new CatalogueFilter(ScopeOf(query.Scope), query.Protocol)).KeptBy(query.State ?? ContractState.Any).ToList();
        var descriptions = await DescriptionsOfAsync(kept, cancellationToken);
        return new(kept.Select(entry => new CatalogueApiViewModel(
            entry.Api.Identity, entry.Import.Owner, entry.Api.Protocol.Name, entry.Import.Date.At, CatalogueAuditViewModel.Of(entry.Audit))
        {
            Description = descriptions.GetValueOrDefault(entry.Api.Identity),
            Proposal = CatalogueProposalViewModel.Of(entry.Proposal),
            Divergences = CatalogueDivergencesViewModel.Of(entry.Divergences, now),
            Examples = CatalogueExamplesViewModel.Of(entry.Examples),
        }))
        {
            VerifiedAt = verification.At,
            Age = verification.Age,
            Stale = verification.IsStaleUnder(threshold),
            Protocols = ApiProtocols.Known,
            RecentChanges = [.. (catalogue?.Comparisons ?? VersionComparisons.None).Select(RecentChangeViewModel.Of)],
        };
    }

    /// <summary>The scope chosen; the user's team spaces are read only for « Mes API ».</summary>
    private CatalogueScope ScopeOf(CatalogueScopeChoice scope) => scope switch
    {
        CatalogueScopeChoice.Mine => CatalogueScope.Mine(authorization.TeamSpaces()),
        CatalogueScopeChoice.Common => CatalogueScope.Common,
        _ => CatalogueScope.All,
    };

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
