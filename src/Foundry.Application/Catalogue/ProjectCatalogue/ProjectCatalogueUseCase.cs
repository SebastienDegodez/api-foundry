using Foundry.Application.Shared.Contract;
using Foundry.Application.Shared.Design;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>
/// Handles <see cref="ProjectCatalogueCommand"/>: reads every REST API Microcks imported with its owner (API ownership
/// rule) and its import date, and writes the internal view of the catalogue, one entry per API name, dated by the clock
/// of the pass. Microcks offers its REST services only (<see cref="IMicrocksContractsGateway"/>); when it does not
/// answer, the pass fails and writes nothing, so the last catalogue stays. Each version a pull request open on a
/// repository bound to the API's team proposes (<see cref="PullRequestContracts"/>, <see cref="IdentifyContractVersionUseCase"/>)
/// is compared with the version in force (<see cref="RetrieveImportedContractUseCase"/>) by <c>diff.classifier v1</c>
/// (<see cref="ClassifyCompatibilityUseCase"/>), dated by the pass (FR-301, NFR-03), starting from the comparisons the
/// previous pass kept (<see cref="ProposedVersionComparison"/>).
/// </summary>
public sealed class ProjectCatalogueUseCase(
    ApiOwnership ownership,
    PullRequestContracts pullRequests,
    IdentifyContractVersionUseCase versions,
    RetrieveImportedContractUseCase imported,
    ClassifyCompatibilityUseCase compatibility,
    ICatalogueStoreGateway store,
    TimeProvider clock)
{
    public void Handle(ProjectCatalogueCommand command)
    {
        var owned = ownership.Imported();
        var entries = CatalogueEntries.MostRecentOf(owned.Select(api =>
            new CatalogueEntry(new ServedApi(api.Api, ApiProtocol.Rest), new ApiImport(api.Owner, new ImportDate(api.ImportedAt)))));
        var now = clock.GetUtcNow();
        var comparison = new ProposedVersionComparison(pullRequests, versions, imported, compatibility, store.Read()?.Comparisons ?? VersionComparisons.None, now);
        var comparisons = comparison.Compare(entries.Select(entry => new BoundApi(entry.Api.Identity, BoundRepositoriesOf(owned, entry.Api.Identity.Name))).ToList());
        store.Write(InternalCatalogue.Of(entries, new CataloguePass(now, comparisons)));
    }

    /// <summary>The bound repositories of every version of this name.</summary>
    private static IReadOnlyList<RepositoryName> BoundRepositoriesOf(IEnumerable<OwnedApi> owned, ApiName name) =>
        [.. owned.Where(api => api.Api.Name == name).SelectMany(api => api.BoundRepositories).Distinct()];
}
