using Foundry.Application.Catalogue.Published;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>
/// The implementation of <see cref="IApiCoverages"/>: what the last pass that could read it kept beside the operations of an API, for
/// the version the catalogue shows (its examples, its comparison with its traffic and the one with the version before it), and the owner
/// of the API at the moment it is asked. No entry point: the downstream adapters call it through the published query.
/// </summary>
public sealed class ApiCoverages(IKeptCatalogueGateway catalogue, IKeptApiOperationsGateway operations) : IApiCoverages
{
    public async Task<ApiCoverage?> OfAsync(ApiName api, CancellationToken cancellationToken) =>
        (await catalogue.ReadAsync(cancellationToken))?.Entries.Named(api) is { Proposal: null } entry
        && entry.Api.HasOpenApiContract()
        && !entry.Import.Owner.IsUnknown()
        && (await operations.ReadAsync(entry.Api.Identity, cancellationToken)) is { Compared: { Settled: { } settled } compared, Operations: var described } kept
        && described.All(operation => operation is { Mocked: not null, Reviewed: not null })
            ? new(
                described.Count,
                described.Count(operation => operation.Mocked is true),
                described.Count(operation => operation.Reviewed is true),
                entry.Import.Owner.Teams.Count > 0)
            {
                ComparedAt = compared.At,
                Settled = settled,
                ChangesTold = kept.ChangesTold,
            }
            : null;
}
