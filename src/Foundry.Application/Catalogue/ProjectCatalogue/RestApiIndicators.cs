using Foundry.Application.Shared.ContractAudits;
using Foundry.Application.Shared.Design;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>
/// What a pass of the projection measures of the REST APIs of the catalogue, whose contract is an OpenAPI one: the audit
/// of each contract that changed (<see cref="ICatalogueAudits"/>, EP-001-S03), dated by the pass, the contract / traffic
/// divergences counted in the window of traffic that ends at the pass (<see cref="ITrafficDivergencesGateway"/>,
/// EP-001-S10), and the comparison of the versions the pull requests of their bound repositories propose
/// (<see cref="ProposedVersionReads"/>, FR-301). An Events or GraphQL API, of which Microcks holds no OpenAPI contract,
/// is never audited, never compared and keeps no divergence (EP-001-S16, Q1).
/// </summary>
public sealed class RestApiIndicators(ICatalogueAudits audits, IProposedVersionSources sources, ITrafficDivergencesGateway divergences)
{
    /// <summary>
    /// Each entry with the state of its audit at this pass, starting from the one <paramref name="last"/> kept, and the
    /// divergences counted for it: a REST API none of whose traffic was counted has no traffic observed.
    /// </summary>
    public IEnumerable<CatalogueEntry> Measured(CatalogueEntries entries, InternalCatalogue? last, DateTimeOffset now)
    {
        var observed = ObservedUntil(now);
        return [.. entries.Select(entry => Observed(Audited(entry, last?.AuditOf(entry) ?? CatalogueAudit.None, now), observed))];
    }

    /// <summary>
    /// The comparisons of the versions proposed for the REST entries at this pass, starting from those <paramref name="last"/>
    /// kept, each API with the bound repositories of every version of its name.
    /// </summary>
    public VersionComparisons Compared(CatalogueEntries entries, IReadOnlyList<OwnedApi> owned, InternalCatalogue? last, DateTimeOffset now) =>
        ProposedVersionReads.Compare(
            new ProposedVersionReads(
                sources.OpenOn,
                sources.ContractsOf,
                sources.OutcomeOf,
                sources.Identify,
                sources.InForce,
                sources.Classify),
            [.. entries
                .Where(entry => entry.Api.HasOpenApiContract())
                .Select(entry => new BoundApi(entry.Api.Identity, BoundRepositoriesOf(owned, entry.Api.Identity.Name)))],
            last?.Comparisons ?? VersionComparisons.None,
            now);

    /// <summary>
    /// The entry with the state of its audit after the audit of its contract at this pass; an Events or GraphQL API, whose
    /// contract is no OpenAPI one, is never audited and keeps no audit.
    /// </summary>
    private CatalogueEntry Audited(CatalogueEntry entry, CatalogueAudit audit, DateTimeOffset now)
    {
        if (!entry.Api.HasOpenApiContract())
        {
            return entry;
        }

        var answer = audits.AuditOf(entry.Api.Identity, entry.Import.Owner, audit.PrintToCompare()?.Digest);
        return entry.AuditedAs(answer switch
        {
            { Outcome: ImportedContractAuditOutcome.Audited, Print: { } print } => CatalogueAudit.Succeeded(new AuditedPrint(print), new FindingCounts(answer.Errors, answer.Warnings), now),
            { Outcome: ImportedContractAuditOutcome.Failed } => audit.Failed(now),
            _ => audit,
        });
    }

    /// <summary>
    /// The entry with the divergences counted for it; an Events or GraphQL API, whose traffic the counts never measure
    /// against an OpenAPI contract, keeps none (Q1).
    /// </summary>
    private static CatalogueEntry Observed(CatalogueEntry entry, Dictionary<ApiIdentity, TrafficDivergences> observed) =>
        entry.Api.HasOpenApiContract() ? entry.ObservedAs(observed.GetValueOrDefault(entry.Api.Identity, TrafficDivergences.NotObserved)) : entry;

    /// <summary>The divergences of each API whose traffic was counted in the window that ends at the pass.</summary>
    private Dictionary<ApiIdentity, TrafficDivergences> ObservedUntil(DateTimeOffset now) =>
        divergences.CountedUntil(now).ToDictionary(
            counted => counted.Api,
            counted => TrafficDivergences.Of(new DivergenceCounts(counted.Breaking, counted.NonBreaking, counted.Accepted), counted.CheckedAt));

    /// <summary>The bound repositories of every version of this name.</summary>
    private static IReadOnlyList<RepositoryName> BoundRepositoriesOf(IEnumerable<OwnedApi> owned, ApiName name) =>
        [.. owned.Where(api => api.Api.Name == name).SelectMany(api => api.BoundRepositories).Distinct()];
}
