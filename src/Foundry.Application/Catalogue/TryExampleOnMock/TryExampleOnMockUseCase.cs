using Foundry.Application.Shared;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>
/// Handles <see cref="TryExampleOnMockQuery"/> (FR-104, FR-105, EP-001-S08): the trial of a reviewed example of an
/// operation on the mock of its API, read in what the last pass of the projection kept
/// (<see cref="IKeptCatalogueGateway"/>, <see cref="IKeptApiOperationsGateway"/>), sent through
/// <see cref="IMicrocksMocksGateway"/> to the mock of the API in the Microcks at <c>microcks</c>, the address the server
/// reaches, and nowhere else (<see cref="MockCall"/>): the answer of the mock as it is, whatever its status. Changes nothing in Foundry. Refused with
/// <see cref="MockAddressUnknownException"/> when Foundry knows no address of Microcks, <see cref="ApiNotInCatalogueException"/>
/// and <see cref="OperationNotFoundException"/> as the page, <see cref="ExampleNotTryableException"/> for an example the
/// page does not offer for the trial or whose request would leave the mock, and <see cref="MockUnreachableException"/> when
/// the mock does not answer: no answer is invented. The values the person changed (P1.5) replace those of the example, and nothing else of its
/// request, else <see cref="TrialValueRefusedException"/> or <see cref="TrialBodyTooLongException"/>; Foundry neither keeps nor logs them.
/// </summary>
public sealed class TryExampleOnMockUseCase(
    IKeptCatalogueGateway catalogue,
    IKeptApiOperationsGateway operations,
    Uri? microcks,
    IMicrocksMocksGateway mocks,
    IUserAuthorization authorization)
{
    private const string QueryPlace = "query";

    public async Task<MockAnswerViewModel> HandleAsync(TryExampleOnMockQuery query, CancellationToken cancellationToken)
    {
        var server = microcks ?? throw new MockAddressUnknownException();
        var seen = await SeenCatalogue.ReadAsync(catalogue, authorization, cancellationToken);
        var entry = seen?.Entries.Named(query.Api) ?? throw new ApiNotInCatalogueException(query.Api);
        seen.RequireOwned(query.Api);
        var api = entry.Api.Identity;
        var described = (await operations.ReadAsync(api, cancellationToken))?.Operations ?? [];
        var operation = described.FirstOrDefault(known => known.Name == query.Operation)
            ?? throw new OperationNotFoundException(query.Api, query.Operation) { Known = [.. described.Select(known => known.Name)] };
        var reviewed = TryableRequest(entry.Examples, new ExampleOfOperation(new OperationKey(operation.Key), query.Example), await operations.ExampleRequestsOfAsync(api, cancellationToken))
            ?? throw new ExampleNotTryableException(query.Api, query.Operation, query.Example);
        var request = query.Changes is { } changes ? Changed(reviewed, changes, operation, described) : reviewed;
        var call = MockCall.Of(MockAddress.Of(server, api), request.Path, request.Query)
            ?? throw new ExampleNotTryableException(query.Api, query.Operation, query.Example);
        var answer = await mocks.SendAsync(call, request.Sent(), cancellationToken);
        return new MockAnswerViewModel(answer.Status, answer.MediaType, answer.Body);
    }

    private static ImportedExampleRequest Changed(ImportedExampleRequest reviewed, TrialChanges changes, CatalogueOperation operation, IEnumerable<CatalogueOperation> described) => reviewed with
    {
        Path = changes.Address.PathOn(new OperationKey(operation.Key), reviewed.Path, described.Select(known => new OperationKey(known.Key))),
        Query = changes.Address.QueryOn(reviewed.Query, operation.Fields.Where(field => field.Place == QueryPlace).Select(field => field.Name)),
        Body = changes.BodyOn(reviewed.Body),
    };

    /// <summary>The request kept of this example when the page offers it for the trial: reviewed by a person, its request kept; none otherwise.</summary>
    private static ImportedExampleRequest? TryableRequest(ApiExamples examples, ExampleOfOperation asked, IReadOnlyList<ImportedExampleRequest> requests) =>
        examples.TryableOf(asked.Operation, requests.Select(request => request.ExampleOf())).Any(example => example.Example == asked)
            ? requests.First(request => request.ExampleOf() == asked)
            : null;
}
