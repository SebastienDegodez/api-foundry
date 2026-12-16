using System.Diagnostics.CodeAnalysis;

namespace Foundry.Application.Catalogue;

/// <summary>
/// Handles <see cref="TryExampleOnMockQuery"/> (FR-104, FR-105, EP-001-S08): relays, from the Foundry server, the request of
/// a reviewed example of the operation, as the last pass kept it (<see cref="IKeptCatalogueGateway"/>,
/// <see cref="IKeptApiOperationsGateway"/>), to the mock of its API in the Microcks at <c>mocks</c>, the address the
/// server reaches, through <see cref="IMicrocksMocksGateway"/>, and answers what the mock answered, as it is; refused with
/// <see cref="MockUnreachableException"/> when the mock does not answer. It writes nothing in Foundry.
/// </summary>
public sealed class TryExampleOnMockUseCase
{
    private readonly IKeptCatalogueGateway catalogue;
    private readonly IKeptApiOperationsGateway operations;
    private readonly Uri? mocks;
    private readonly IMicrocksMocksGateway mock;

    public TryExampleOnMockUseCase(IKeptCatalogueGateway catalogue, IKeptApiOperationsGateway operations, Uri? mocks, IMicrocksMocksGateway mock)
    {
        this.catalogue = catalogue;
        this.operations = operations;
        this.mocks = mocks;
        this.mock = mock;
    }

    [SuppressMessage("Performance", "CA1822", Justification = "Skeleton written with the failing acceptance tests: the relay reads its ports once delivered")]
    public Task<MockAnswerViewModel> HandleAsync(TryExampleOnMockQuery query, CancellationToken cancellationToken) =>
        Task.FromResult<MockAnswerViewModel>(default!);
}
