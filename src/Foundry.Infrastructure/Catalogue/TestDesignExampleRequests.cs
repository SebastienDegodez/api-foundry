using Foundry.Application.Catalogue;
using Foundry.Application.Design.Published;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.Catalogue;

/// <summary>
/// Adapter of <see cref="IExampleRequestsGateway"/> (FR-104, EP-001-S08): asks Test design's published
/// <see cref="IDesignImportedExampleRequests"/> for the requests of the examples Microcks imported for an API and translates
/// each into the request of the catalogue, its path resolved with the path parameters of the example and its other
/// parameters in the query string (<see cref="ExampleTarget.Resolved"/>). Microcks not answering is the catalogue's
/// <see cref="CatalogueMicrocksUnavailableException"/>. The composition of the two contexts lives here, never in a use case.
/// </summary>
internal sealed class TestDesignExampleRequests(IDesignImportedExampleRequests imported) : IExampleRequestsGateway
{
    public async Task<IReadOnlyList<ImportedExampleRequest>> RequestsOfAsync(ApiIdentity api, CancellationToken cancellationToken)
    {
        try
        {
            return [.. (await imported.RequestsOfAsync(api, cancellationToken)).Select(Translated)];
        }
        catch (MicrocksUnavailableException unavailable)
        {
            throw new CatalogueMicrocksUnavailableException(unavailable);
        }
    }

    private static ImportedExampleRequest Translated(PublishedExampleRequest published)
    {
        var operation = new OperationKey(published.Operation);
        var target = ExampleTarget.Resolved(operation, published.Parameters.Select(parameter => new RequestParameter(parameter.Name, parameter.Value)));
        return new ImportedExampleRequest(operation, published.Example, target.Method, target.Address.Path, target.Address.Query, published.Body)
        {
            Headers = published.Headers.DistinctBy(header => header.Name, StringComparer.OrdinalIgnoreCase)
                .ToDictionary(header => header.Name, header => header.Value, StringComparer.OrdinalIgnoreCase),
        };
    }
}
