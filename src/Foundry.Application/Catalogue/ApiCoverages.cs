using Foundry.Application.Catalogue.Published;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>
/// The implementation of <see cref="IApiCoverages"/>: the delivered examples and the owner the last pass kept of an API, with its
/// operations and what Microcks held for each. A pass reads the operations of a version after its examples and its owner, so
/// operations kept with their mock tell that the rest was read too. No entry point: the downstream adapters call it through the
/// published query.
/// </summary>
public sealed class ApiCoverages(IKeptCatalogueGateway catalogue, IKeptApiOperationsGateway operations) : IApiCoverages
{
    public async Task<ApiCoverage?> OfAsync(ApiName api, CancellationToken cancellationToken) =>
        (await catalogue.ReadAsync(cancellationToken))?.Entries.Named(api) is { Proposal: null } entry
        && entry.Api.HasOpenApiContract()
        && !entry.Import.Owner.IsUnknown()
        && (await operations.ReadAsync(entry.Api.Identity, cancellationToken))?.Operations is { } described
        && described.All(operation => operation.Mocked is not null)
            ? CoverageOf(entry, described, await operations.ExampleRequestsOfAsync(entry.Api.Identity, cancellationToken))
            : null;

    private static ApiCoverage CoverageOf(CatalogueEntry entry, IReadOnlyList<CatalogueOperation> described, IReadOnlyList<ImportedExampleRequest> requests)
    {
        var imported = requests.Select(request => request.ExampleOf()).ToList();
        return new(
            described.Count,
            described.Count(operation => operation.Mocked is true),
            described.Count(operation => entry.Examples.TryableOf(new OperationKey(operation.Key), imported).Count > 0),
            entry.Import.Owner.Teams.Count > 0);
    }
}
