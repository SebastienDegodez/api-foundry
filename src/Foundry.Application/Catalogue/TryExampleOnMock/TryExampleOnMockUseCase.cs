using System.Diagnostics.CodeAnalysis;

namespace Foundry.Application.Catalogue;

/// <summary>
/// Handles <see cref="TryExampleOnMockQuery"/> (FR-104, FR-105, EP-001-S08): the trial of a reviewed example of an
/// operation on the mock of its API, read in what the last pass of the projection kept
/// (<see cref="IKeptCatalogueGateway"/>, <see cref="IKeptApiOperationsGateway"/>), sent through
/// <see cref="IMicrocksMocksGateway"/> to the mock of the API in the Microcks at <c>mocks</c>, the address the server
/// reaches, and nowhere else.
/// </summary>
public sealed class TryExampleOnMockUseCase(
    IKeptCatalogueGateway catalogue,
    IKeptApiOperationsGateway operations,
    Uri? mocks,
    IMicrocksMocksGateway microcks)
{
    private readonly IKeptCatalogueGateway catalogue = catalogue;
    private readonly IKeptApiOperationsGateway operations = operations;
    private readonly Uri? mocks = mocks;
    private readonly IMicrocksMocksGateway microcks = microcks;

    [SuppressMessage("Performance", "CA1822", Justification = "Skeleton of the outer loop: DELIVER reads the ports here")]
    public Task<MockAnswerViewModel> HandleAsync(TryExampleOnMockQuery query, CancellationToken cancellationToken) =>
        Task.FromResult(new MockAnswerViewModel(0, string.Empty, string.Empty));
}
