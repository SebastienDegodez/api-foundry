using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>
/// Handles <see cref="TryExampleOnMockQuery"/> (FR-104, FR-105, EP-001-S08): relays, from the Foundry server, the request of
/// a reviewed example of the operation, as the last pass kept it (<see cref="IKeptCatalogueGateway"/>,
/// <see cref="IKeptApiOperationsGateway"/>), to the mock of its API in the Microcks at <c>mocks</c>, the address the
/// server reaches, through <see cref="IMicrocksMocksGateway"/>, and answers what the mock answered, as it is, whatever its
/// status; refused with <see cref="MockUnreachableException"/> when the mock does not answer. The examples it tries are
/// those the page offers (<see cref="TryableExamples"/>), and the call never leaves the mock (<see cref="MockCall"/>):
/// any other is refused with <see cref="ExampleNotTryableException"/>; with <see cref="MockAddressUnknownException"/> when
/// Foundry knows no address of Microcks; with <see cref="ApiNotInCatalogueException"/> and
/// <see cref="OperationNotFoundException"/> as the page. It writes nothing in Foundry.
/// </summary>
public sealed class TryExampleOnMockUseCase(IKeptCatalogueGateway catalogue, IKeptApiOperationsGateway operations, Uri? mocks, IMicrocksMocksGateway mock)
{
    public async Task<MockAnswerViewModel> HandleAsync(TryExampleOnMockQuery query, CancellationToken cancellationToken)
    {
        var entry = (await catalogue.ReadAsync(cancellationToken))?.Entries.Named(query.Api) ?? throw new ApiNotInCatalogueException(query.Api);
        var api = entry.Api.Identity;
        var operation = (await operations.ReadAsync(api, cancellationToken))?.Operations.FirstOrDefault(described => described.Name == query.Operation)
            ?? throw new OperationNotFoundException(query.Api, query.Operation);
        var address = new Uri(mocks is null ? throw new MockAddressUnknownException() : MockAddress.Of(mocks, api).Value);
        var kept = ImportedExampleRequest.Kept(await operations.RequestsOfAsync(api, cancellationToken));
        var tryable = TryableExamples.Of(entry.Examples, kept, new OperationKey(operation.Key)).Named(query.Example) is { } offered
            && MockCall.Of(address, offered.Request.Target.Route) is not null
                ? offered
                : throw new ExampleNotTryableException(query.Api, query.Operation, query.Example);
        var answer = await mock.SendAsync(address, ImportedExampleRequest.Of(tryable.Example.Example, tryable.Request), cancellationToken);
        return new MockAnswerViewModel(answer.Status, answer.MediaType, answer.Body);
    }
}
