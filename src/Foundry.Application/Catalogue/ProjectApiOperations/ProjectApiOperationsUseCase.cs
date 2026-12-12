// Skeleton of the red acceptance tests (EP-001-S04): DELIVER gives it its behaviour and removes this pragma.
#pragma warning disable CS9113, CA1822
using Foundry.Application.Shared.Contract;
using Foundry.Application.Shared.Design;

namespace Foundry.Application.Catalogue;

/// <summary>
/// Handles <see cref="ProjectApiOperationsCommand"/> (FR-103), after <see cref="ProjectCatalogueUseCase"/> in the same pass:
/// for each API of the catalogue the pass kept, the text of its contract read from Microcks
/// (<see cref="RetrieveImportedContractTextUseCase"/>, Test design) and its operations described by Contract governance
/// (<see cref="DescribeContractOperationsUseCase"/>), kept by <see cref="IApiOperationsStoreGateway"/>.
/// </summary>
public sealed class ProjectApiOperationsUseCase(
    ICatalogueStoreGateway catalogue,
    RetrieveImportedContractTextUseCase texts,
    DescribeContractOperationsUseCase descriptions,
    IApiOperationsStoreGateway operations)
{
    public void Handle(ProjectApiOperationsCommand command)
    {
    }
}
