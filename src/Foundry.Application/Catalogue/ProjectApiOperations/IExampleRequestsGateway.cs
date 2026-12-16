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
    string Body);
