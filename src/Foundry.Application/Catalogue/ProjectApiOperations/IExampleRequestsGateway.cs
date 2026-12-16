using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>
/// Port of <see cref="ProjectApiOperationsUseCase"/> (FR-104, FR-105, EP-001-S08): the request of each example Microcks
/// imported for a version of an API, so that the pass keeps, beside the operations, the request of each reviewed example
/// that pre-fills the trial on the mock. Owned by the catalogue, so that no use case of the catalogue calls a use case of
/// Test design and no page reads Microcks: the adapter asks Test design's published query.
/// </summary>
public interface IExampleRequestsGateway
{
    /// <summary>The request of each example Microcks imported for this version of the API; none when Microcks holds none.</summary>
    ValueTask<IReadOnlyList<ImportedExampleRequest>> RequestsOfAsync(ApiIdentity api, CancellationToken cancellationToken);
}

/// <summary>
/// The request of an example as Microcks imported it: the operation by its key (<c>POST /refunds</c>), the name of the
/// example, its verb, its path resolved with the path parameters of the example (<c>/refunds</c>), its query string (empty
/// when none), the headers it declares and its body as text (empty when none).
/// </summary>
public sealed record ImportedExampleRequest(
    string Operation,
    string Example,
    string Method,
    string Path,
    string Query,
    IReadOnlyDictionary<string, string> Headers,
    string Body)
{
    /// <summary>The request of this example, as the pass kept it.</summary>
    public static ImportedExampleRequest Of(ExampleOfOperation example, ExampleRequest request)
    {
        var (target, message) = (request.Target, request.Message);
        return new(example.Operation.Value, example.Name, target.Method, target.Route.Path, target.Route.Query, message.Headers, message.Body);
    }

    /// <summary>The requests kept for an API, each of its example.</summary>
    public static ExampleRequests Kept(IEnumerable<ImportedExampleRequest> requests) =>
        ExampleRequests.Of(requests.Select(request => KeyValuePair.Create(request.ExampleOf(), request.Request())));

    /// <summary>Which example of which operation this request is of.</summary>
    public ExampleOfOperation ExampleOf() => new(new OperationKey(Operation), Example);

    /// <summary>This request as the catalogue reads it.</summary>
    public ExampleRequest Request() => new(new ExampleTarget(Method, new ExampleRoute(Path, Query)), new ExampleMessage(Headers, Body));
}
