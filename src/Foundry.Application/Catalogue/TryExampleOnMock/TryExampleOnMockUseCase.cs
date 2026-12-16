using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>
/// Handles <see cref="TryExampleOnMockQuery"/> (FR-104, FR-105, EP-001-S08): the trial of an operation on the mock of its API,
/// pre-filled by an example a person reviewed, read in what the last pass of the projection kept
/// (<see cref="IKeptCatalogueGateway"/>, <see cref="IKeptApiOperationsGateway"/>), sent through
/// <see cref="IMicrocksMocksGateway"/> to the mock of the API in the Microcks at <c>mocks</c>, the address the server reaches,
/// and nowhere else (<see cref="MockCall"/>); the answer of the mock as it is, whatever its status, or
/// <see cref="MockUnreachableException"/> when the mock does not answer: Foundry invents no answer and keeps nothing (CQS).
/// Refused with <see cref="MockAddressUnknownException"/> when Foundry knows no Microcks, with
/// <see cref="ApiNotInCatalogueException"/>, <see cref="OperationNotFoundException"/> as the page, and with
/// <see cref="ExampleNotTryableException"/> for an example the page does not offer for the trial.
/// </summary>
public sealed class TryExampleOnMockUseCase(
    IKeptCatalogueGateway catalogue,
    IKeptApiOperationsGateway operations,
    Uri? mocks,
    IMicrocksMocksGateway mocksOfMicrocks)
{
    public async Task<MockAnswerViewModel> HandleAsync(TryExampleOnMockQuery query, CancellationToken cancellationToken)
    {
        var microcks = mocks ?? throw new MockAddressUnknownException(query.Api);
        var entry = (await catalogue.ReadAsync(cancellationToken))?.Entries.Named(query.Api) ?? throw new ApiNotInCatalogueException(query.Api);
        var api = entry.Api.Identity;
        var operation = (await operations.ReadAsync(api, cancellationToken))?.Operations.FirstOrDefault(described => described.Name == query.Operation)
            ?? throw new OperationNotFoundException(query.Api, query.Operation);
        var tryable = TryableExamples.Of(entry.Examples, await operations.RequestsOfAsync(api, cancellationToken), new OperationKey(operation.Key)).Named(query.Example);
        var mock = new Uri(MockAddress.Of(microcks, api).Value);
        if (tryable is null || MockCall.Within(mock, tryable.Request.Target.Address) is null)
        {
            throw new ExampleNotTryableException(query.Api, query.Operation, query.Example);
        }

        var answer = await mocksOfMicrocks.SendAsync(mock, ImportedExampleRequest.Of(tryable.Example.Example, tryable.Request), cancellationToken);
        return new MockAnswerViewModel(answer.Status, answer.MediaType, answer.Body);
    }
}
