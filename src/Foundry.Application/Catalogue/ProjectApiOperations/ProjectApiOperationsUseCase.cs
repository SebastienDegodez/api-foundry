using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>
/// Handles <see cref="ProjectApiOperationsCommand"/> (FR-103), after <see cref="ProjectCatalogueUseCase"/> in the same pass:
/// for each REST API of the catalogue the pass kept, whatever its owner, the text of its contract read from Microcks and its
/// operations described, both through <see cref="IApiContractTextsGateway"/>, kept for its version by
/// <see cref="IApiOperationsStoreGateway"/>. An API whose contract cannot be described (none in Microcks, a text that
/// cannot be read or is no OpenAPI 3.x document, Microcks not answering for it) keeps the operations kept before, and the
/// others are described. An Events or GraphQL API, of which Microcks holds no OpenAPI contract, is never described
/// (EP-001-S16). Beside its operations, each API keeps their traffic counted in the window that ends at the pass, read
/// through <see cref="IOperationTrafficGateway"/> and dated by the pass (EP-001-S11): an API whose operations are kept as
/// before keeps their counts and their date as before, so that they grow stale. Beside them, each API keeps the request of
/// each example a person reviewed and a merged pull request delivered, as the pass of the delivered examples kept them on
/// its entry, read through <see cref="IExampleRequestsGateway"/>, which pre-fills the trial of the operation on its mock
/// (EP-001-S08): never the request of an example the team's rule accepted. An API whose requests cannot be read now
/// keeps its operations and its requests as before, as one whose contract cannot be described.
/// </summary>
public sealed class ProjectApiOperationsUseCase(
    ICatalogueStoreGateway catalogue,
    IApiContractTextsGateway contracts,
    IApiOperationsStoreGateway operations,
    IOperationTrafficGateway traffic,
    IExampleRequestsGateway requests)
{
    public async Task HandleAsync(ProjectApiOperationsCommand command, CancellationToken cancellationToken)
    {
        if (await catalogue.ReadAsync(cancellationToken) is not { } kept)
        {
            return;
        }

        var counted = (await traffic.CountedUntilAsync(kept.ProjectedAt, cancellationToken)).ToDictionary(observed => observed.Api);
        foreach (var entry in kept.Entries.Where(entry => entry.Api.HasOpenApiContract()))
        {
            await DescribeAsync(entry, kept.ProjectedAt, counted.GetValueOrDefault(entry.Api.Identity), cancellationToken);
        }
    }

    private async Task DescribeAsync(CatalogueEntry entry, DateTimeOffset pass, ObservedApiTraffic? observed, CancellationToken cancellationToken)
    {
        var api = entry.Api.Identity;
        if (await TextOfAsync(api, cancellationToken) is { } text && await contracts.OperationsAsync(text.Content, cancellationToken) is { } described
            && await RequestsOfAsync(api, cancellationToken) is { } imported)
        {
            // The write of the operations of an API is its one write: it takes the stop token, refuses a stop of the host before it writes, and ends the pass.
            await operations.WriteAsync(api, described, OperationsTraffic.Of(pass, described, observed), imported.ReviewedIn(entry.Examples), cancellationToken);
        }
    }

    /// <summary>The requests of the examples Microcks imported for the API; none when they cannot be read now.</summary>
    private async Task<ExampleRequests?> RequestsOfAsync(ApiIdentity api, CancellationToken cancellationToken)
    {
        try
        {
            return ExampleRequests.Of((await requests.RequestsOfAsync(api, cancellationToken)).Select(request => request.OfExample()));
        }
        catch (CatalogueMicrocksUnavailableException)
        {
            return null;
        }
    }

    /// <summary>The text of the contract of the API; none when it cannot be read now.</summary>
    private async Task<ImportedContractText?> TextOfAsync(ApiIdentity api, CancellationToken cancellationToken)
    {
        try
        {
            return await contracts.TextOfAsync(api, cancellationToken);
        }
        catch (CatalogueContractUnavailableException)
        // Stryker disable once Block : Stryker ends the mutated method with return default, the null this block returns
        {
            return null;
        }
    }
}
