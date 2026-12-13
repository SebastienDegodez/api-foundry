using Foundry.Application.Shared.Contract;
using Foundry.Application.Shared.ContractAudits;
using Foundry.Application.Shared.Design;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>
/// Handles <see cref="ProjectCatalogueCommand"/>: reads every REST API Microcks imported with its owner (API ownership
/// rule) and its import date, and writes the internal view of the catalogue, one entry per API name, dated by the clock
/// of the pass. Microcks offers its REST services only (<see cref="IMicrocksContractsGateway"/>); when it does not
/// answer, the pass fails and writes nothing, so the last catalogue stays. Each entry kept is audited by
/// <see cref="AuditImportedContractUseCase"/> when its contract changed (EP-001-S03), dated by the pass: the internal view
/// keeps its dated summary, or the date of its failure beside its last successful summary, and nothing else of it. Each
/// version a pull request open on a repository bound to the API's team proposes (<see cref="PullRequestContracts"/>,
/// <see cref="IdentifyContractVersionUseCase"/>) is compared with the version in force
/// (<see cref="RetrieveImportedContractUseCase"/>) by <c>diff.classifier v1</c> (<see cref="ClassifyCompatibilityUseCase"/>),
/// dated by the pass (FR-301, NFR-03), starting from the comparisons the previous pass kept
/// (<see cref="ProposedVersionComparer"/>). Each entry keeps the contract / traffic divergences its port counts in the
/// traffic of the window that ends at the pass (<see cref="ITrafficDivergencesGateway"/>, EP-001-S10): an API none of whose
/// traffic was counted there has no traffic observed.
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
    TimeProvider clock)
{
    public void Handle(ProjectCatalogueCommand command)
    {
        var last = store.Read();
        var owned = ownership.Imported();
        var entries = CatalogueEntries.MostRecentOf(owned.Select(api =>
            new CatalogueEntry(new ServedApi(api.Api, ApiProtocol.Rest), new ApiImport(api.Owner, new ImportDate(api.ImportedAt)))));
        var now = clock.GetUtcNow();
        var observed = ObservedUntil(now);
        var audited = CatalogueEntries.Of(
            entries.Select(entry => Audited(entry, last?.AuditOf(entry) ?? CatalogueAudit.None, now)
                .ObservedAs(observed.GetValueOrDefault(entry.Api.Identity, TrafficDivergences.NotObserved))),
            FirstVersionsOf(entries));
        var comparer = new ProposedVersionComparer(pullRequests, versions, imported, compatibility, last?.Comparisons ?? VersionComparisons.None, now);
        var comparisons = comparer.Compare(entries.Select(entry => new BoundApi(entry.Api.Identity, BoundRepositoriesOf(owned, entry.Api.Identity.Name))).ToList());
        store.Write(InternalCatalogue.Of(audited, new CataloguePass(now, comparisons)));
    }

    /// <summary>The entry with the state of its audit after the audit of its contract at this pass.</summary>
    private CatalogueEntry Audited(CatalogueEntry entry, CatalogueAudit audit, DateTimeOffset now)
    {
        var answer = audits.Handle(new AuditImportedContractQuery(entry.Api.Identity, entry.Import.Owner, audit.PrintToCompare()?.Digest));
        return entry.AuditedAs(answer switch
        {
            { Outcome: ImportedContractAuditOutcome.Audited, Print: { } print } => CatalogueAudit.Succeeded(new AuditedPrint(print), new FindingCounts(answer.Errors, answer.Warnings), now),
            { Outcome: ImportedContractAuditOutcome.Failed } => audit.Failed(now),
            _ => audit,
        });
    }

    /// <summary>The divergences of each API whose traffic was counted in the window that ends at the pass.</summary>
    private Dictionary<ApiIdentity, TrafficDivergences> ObservedUntil(DateTimeOffset now) =>
        divergences.CountedUntil(now).ToDictionary(
            counted => counted.Api,
            counted => TrafficDivergences.Of(new DivergenceCounts(counted.Breaking, counted.NonBreaking, counted.Accepted), counted.CheckedAt));

    /// <summary>The names of these entries Microcks holds in one version alone.</summary>
    private static IEnumerable<ApiName> FirstVersionsOf(CatalogueEntries entries) =>
        entries.Select(entry => entry.Api.Identity.Name).Where(entries.IsFirstVersion);

    /// <summary>The bound repositories of every version of this name.</summary>
    private static IReadOnlyList<RepositoryName> BoundRepositoriesOf(IEnumerable<OwnedApi> owned, ApiName name) =>
        [.. owned.Where(api => api.Api.Name == name).SelectMany(api => api.BoundRepositories).Distinct()];
}
