using Foundry.Application.Shared.Contract;
using Foundry.Application.Shared.ContractAudits;
using Foundry.Application.Shared.Design;
using Foundry.Application.Shared.Proposal;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>
/// Handles <see cref="ProjectCatalogueCommand"/>: reads every REST, Events and GraphQL API Microcks serves with its
/// protocol, its owner (API ownership rule) and its import date (<see cref="ApiOwnership.Served"/>), and writes the internal
/// view of the catalogue, one entry per API name, dated by the clock of the pass (FR-101, FR-102); when Microcks does not
/// answer, the pass fails and writes nothing, so the last catalogue stays. Each REST entry kept is audited by
/// <see cref="AuditImportedContractUseCase"/> when its contract changed (EP-001-S03), dated by the pass: the internal view
/// keeps its dated summary, or the date of its failure beside its last successful summary, and nothing else of it; an
/// Events or GraphQL entry is never audited, never compared and keeps no divergence, since Microcks holds no OpenAPI
/// contract of it (EP-001-S16, Q1). Each
/// version a pull request open on a repository bound to the API's team proposes (<see cref="PullRequestContracts"/>,
/// <see cref="IdentifyContractVersionUseCase"/>) is compared with the version in force
/// (<see cref="RetrieveImportedContractUseCase"/>) by <c>diff.classifier v1</c> (<see cref="ClassifyCompatibilityUseCase"/>),
/// dated by the pass (FR-301, NFR-03), starting from the comparisons the previous pass kept
/// (<see cref="ProposedVersionComparer"/>). Each entry keeps the contract / traffic divergences its port counts in the
/// traffic of the window that ends at the pass (<see cref="ITrafficDivergencesGateway"/>, EP-001-S10): a REST API none of whose
/// traffic was counted there has no traffic observed. Then each contract Proposal and decision proposed from traffic
/// (<see cref="IProposedApisGateway"/>) lists an API without contract, for a name Microcks does not hold, neither audited
/// nor compared, with the dated review and the shape of its proposed contract (EP-001-S15, FR-107).
/// </summary>
public sealed class ProjectCatalogueUseCase(
    ApiOwnership ownership,
    AuditImportedContractUseCase audits,
    PullRequestContracts pullRequests,
    IdentifyContractVersionUseCase versions,
    RetrieveImportedContractUseCase imported,
    ClassifyCompatibilityUseCase compatibility,
    ITrafficDivergencesGateway divergences,
    ICatalogueStoreGateway store,
    TimeProvider clock,
    IProposedApisGateway proposedApis)
{
    public void Handle(ProjectCatalogueCommand command)
    {
        var last = store.Read();
        var owned = ownership.Served();
        var entries = CatalogueEntries.MostRecentOf(owned.Select(api =>
            new CatalogueEntry(new ServedApi(api.Api, ProtocolOf(api.Protocol)), new ApiImport(api.Owner, new ImportDate(api.ImportedAt)))));
        var now = clock.GetUtcNow();
        var observed = ObservedUntil(now);
        var audited = CatalogueEntries.Of(
            entries.Select(entry => Observed(Audited(entry, last?.AuditOf(entry) ?? CatalogueAudit.None, now), observed)),
            FirstVersionsOf(entries));
        var comparer = new ProposedVersionComparer(pullRequests, versions, imported, compatibility, last?.Comparisons ?? VersionComparisons.None, now);
        var comparisons = comparer.Compare(entries
            .Where(entry => entry.Api.HasOpenApiContract())
            .Select(entry => new BoundApi(entry.Api.Identity, BoundRepositoriesOf(owned, entry.Api.Identity.Name)))
            .ToList());
        store.Write(InternalCatalogue.Of(audited.With(proposedApis.Proposed().Select(WithoutContract)), new CataloguePass(now, comparisons)));
    }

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

        var answer = audits.Handle(new AuditImportedContractQuery(entry.Api.Identity, entry.Import.Owner, audit.PrintToCompare()?.Digest));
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

    /// <summary>The protocol of the catalogue under which Microcks serves an API.</summary>
    private static ApiProtocol ProtocolOf(ImportedApiProtocol protocol) => protocol switch
    {
        ImportedApiProtocol.Events => ApiProtocol.Events,
        ImportedApiProtocol.GraphQl => ApiProtocol.GraphQl,
        _ => ApiProtocol.Rest,
    };

    /// <summary>The divergences of each API whose traffic was counted in the window that ends at the pass.</summary>
    private Dictionary<ApiIdentity, TrafficDivergences> ObservedUntil(DateTimeOffset now) =>
        divergences.CountedUntil(now).ToDictionary(
            counted => counted.Api,
            counted => TrafficDivergences.Of(new DivergenceCounts(counted.Breaking, counted.NonBreaking, counted.Accepted), counted.CheckedAt));

    /// <summary>The API without contract a contract proposed from traffic stands for, owned by the team that received it.</summary>
    private static CatalogueEntry WithoutContract(ProposedApiViewModel proposed) => CatalogueEntry.WithoutContract(
        new ServedApi(ApiIdentity.Of(proposed.Api, proposed.Version), ApiProtocol.Rest),
        ApiOwner.Of([proposed.TeamSpace]),
        new ContractProposal(
            new ProposalReview(StateOf(proposed.State), new ReviewDates(proposed.ProposedAt, proposed.DecidedAt)),
            new ProposedShape([.. proposed.Operations.Select(operation => new ShapeOperation(
                new ShapeRoute(operation.Method, operation.Path),
                [.. operation.Fields.Select(field => new ShapeField(new FieldSpot(field.Place, field.Path), new FieldKind(field.Required, field.Types)))]))])));

    private static ProposalReviewState StateOf(ProposedApiState state) => state switch
    {
        ProposedApiState.Accepted => ProposalReviewState.Accepted,
        ProposedApiState.Rejected => ProposalReviewState.Rejected,
        _ => ProposalReviewState.InReview,
    };

    /// <summary>The names of these entries Microcks holds in one version alone.</summary>
    private static IEnumerable<ApiName> FirstVersionsOf(CatalogueEntries entries) =>
        entries.Select(entry => entry.Api.Identity.Name).Where(entries.IsFirstVersion);

    /// <summary>The bound repositories of every version of this name.</summary>
    private static IReadOnlyList<RepositoryName> BoundRepositoriesOf(IEnumerable<OwnedApi> owned, ApiName name) =>
        [.. owned.Where(api => api.Api.Name == name).SelectMany(api => api.BoundRepositories).Distinct()];
}
