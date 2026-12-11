using Foundry.Application.Shared.Contract;
using Foundry.Application.Shared.Design;
using Foundry.Domain.Catalogue;

namespace Foundry.Application.Catalogue;

/// <summary>
/// Handles <see cref="ProjectCatalogueCommand"/>: reads every REST API Microcks imported with its owner (API ownership
/// rule) and its import date, and writes the internal view of the catalogue, one entry per API name, dated by the clock
/// of the pass. Microcks offers its REST services only (<see cref="IMicrocksContractsGateway"/>); when it does not
/// answer, the pass fails and writes nothing, so the last catalogue stays. Each version a pull request open on a
/// repository bound to the API's team proposes (<see cref="PullRequestContracts"/>, <see cref="IdentifyContractVersionUseCase"/>)
/// is compared with the version in force (<see cref="RetrieveImportedContractUseCase"/>) by <c>diff.classifier v1</c>
/// (<see cref="ClassifyCompatibilityUseCase"/>), dated by the pass (FR-301, NFR-03).
/// </summary>
// Skeleton of EP-003-S02 (DISTILL): DELIVER reads the pull requests, the versions and the compatibility; the suppression goes with it.
#pragma warning disable CS9113
public sealed class ProjectCatalogueUseCase(
    ApiOwnership ownership,
    PullRequestContracts pullRequests,
    IdentifyContractVersionUseCase versions,
    RetrieveImportedContractUseCase imported,
    ClassifyCompatibilityUseCase compatibility,
    ICatalogueStoreGateway store,
    TimeProvider clock)
#pragma warning restore CS9113
{
    public void Handle(ProjectCatalogueCommand command)
    {
        var entries = ownership.Imported().Select(owned =>
            new CatalogueEntry(new ServedApi(owned.Api, ApiProtocol.Rest), new ApiImport(owned.Owner, new ImportDate(owned.ImportedAt))));
        store.Write(InternalCatalogue.Of(entries, clock.GetUtcNow()));
    }
}
