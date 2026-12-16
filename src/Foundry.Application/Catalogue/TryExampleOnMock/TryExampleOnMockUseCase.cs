namespace Foundry.Application.Catalogue;

/// <summary>
/// Handles <see cref="TryExampleOnMockQuery"/> (FR-104, FR-105, EP-001-S08): the trial of an operation on the mock of its API,
/// pre-filled by an example a person reviewed, read in what the last pass of the projection kept
/// (<see cref="IKeptCatalogueGateway"/>, <see cref="IKeptApiOperationsGateway"/>), sent through
/// <see cref="IMicrocksMocksGateway"/> to the mock of the API in the Microcks at <c>mocks</c>, the address the server reaches,
/// and nowhere else; the answer of the mock as it is, or <see cref="MockUnreachableException"/> when the mock does not answer.
/// Skeleton of DISTILL: DELIVER writes its behaviour.
/// </summary>
public sealed class TryExampleOnMockUseCase(
    IKeptCatalogueGateway catalogue,
    IKeptApiOperationsGateway operations,
    Uri? mocks,
    IMicrocksMocksGateway mocksOfMicrocks)
{
    public Task<MockAnswerViewModel> HandleAsync(TryExampleOnMockQuery query, CancellationToken cancellationToken)
    {
        // The ports DELIVER reads; the skeleton answers the empty value of its type.
        _ = (catalogue, operations, mocks, mocksOfMicrocks);
        return Task.FromResult<MockAnswerViewModel>(null!);
    }
}
