using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>
/// Handles <see cref="ProjectApiOperationsCommand"/> (FR-103), after <see cref="ProjectCatalogueUseCase"/> in the same pass:
/// for each REST API of the catalogue the pass kept, whatever its owner, the text of its contract read from Microcks and its
/// operations described, both through <see cref="IApiContractTextsGateway"/>, kept for its version by
/// <see cref="IApiOperationsStoreGateway"/>. An API whose contract cannot be described (none in Microcks, a text that
/// cannot be read or is no OpenAPI 3.x document, Microcks not answering for it) keeps the operations kept before, and the
/// others are described. A GraphQL API, of which Microcks holds no OpenAPI contract, is never described (EP-001-S16); an
/// Events API keeps the operations Microcks serves for it, each named by its direction then its channel, without field
/// (EP-001-S24). Beside its operations, each API keeps their traffic counted in the window that ends at the pass, read
/// through <see cref="IOperationTrafficGateway"/> and dated by the pass (EP-001-S11): an API whose operations are kept as
/// before keeps their counts and their date as before, so that they grow stale. Beside its operations, each API keeps the
/// request of each of its reviewed examples Microcks imported, read through <see cref="IExampleRequestsGateway"/>, which
/// pre-fills the trial of the page of its operation (EP-001-S08), and each operation whether Microcks holds an example of it,
/// whoever wrote it, so that its mock answers, and whether it holds a reviewed one; and the text of its contract, from which the mocks of the
/// partners are written (FR-604).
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

        foreach (var entry in kept.Entries.Where(entry => entry.Api.ServesEvents()))
        {
            await ListEventsAsync(entry.Api.Identity, kept.ProjectedAt, cancellationToken);
        }
    }

    /// <summary>
    /// The operations Microcks serves for an Events API, kept for its version without traffic nor example (EP-001-S24); those
    /// kept before when Microcks serves none or does not answer.
    /// </summary>
    private async Task ListEventsAsync(ApiIdentity api, DateTimeOffset pass, CancellationToken cancellationToken)
    {
        if (await EventsOfAsync(api, cancellationToken) is { } described)
        {
            await operations.WriteAsync(api, described, OperationsTraffic.Of(pass, described, null), [], cancellationToken);
        }
    }

    /// <summary>The operations Microcks serves for the Events API; none when it cannot be read now.</summary>
    private async Task<CatalogueOperationDescription?> EventsOfAsync(ApiIdentity api, CancellationToken cancellationToken)
    {
        try
        {
            return await contracts.EventOperationsAsync(api, cancellationToken);
        }
        catch (CatalogueContractUnavailableException)
        // Stryker disable once Block : Stryker ends the mutated method with return default, the null this block returns
        {
            return null;
        }
    }

    private async Task DescribeAsync(CatalogueEntry entry, DateTimeOffset pass, ObservedApiTraffic? observed, CancellationToken cancellationToken)
    {
        var api = entry.Api.Identity;
        if (await TextOfAsync(api, cancellationToken) is { } text && await contracts.OperationsAsync(text.Content, cancellationToken) is { } described)
        {
            var imported = await ImportedRequestsAsync(api, cancellationToken);
            // Those kept before when Microcks does not give them now; never one the team's rule accepted.
            var reviewed = imported?.Where(request => entry.Examples.HasReviewed(request.ExampleOf())).ToList()
                ?? await operations.ExampleRequestsOfAsync(api, cancellationToken);
            // The write of the operations of an API is its one write: it takes the stop token, refuses a stop of the host before it writes, and ends the pass.
            await operations.WriteAsync(api, (await CoveredAsync(entry, described, imported, cancellationToken)) with { Text = text.Content }, OperationsTraffic.Of(pass, described, observed), reviewed, cancellationToken);
        }
    }

    /// <summary>
    /// These operations, each told whether its mock answers and whether an example of it was reviewed, delivered and imported; as kept
    /// before for this version when Microcks, or for the reviewed ones a journal of the deliveries, could not be read whole: not told
    /// when nothing was kept.
    /// </summary>
    private async Task<CatalogueOperationDescription> CoveredAsync(
        CatalogueEntry entry, CatalogueOperationDescription described, IReadOnlyList<ImportedExampleRequest>? imported, CancellationToken cancellationToken)
    {
        var reviewed = entry.Examples.ReadWhole ? imported?.Where(request => entry.Examples.HasReviewed(request.ExampleOf())).ToList() : null;
        var before = reviewed is null ? (await operations.ReadAsync(entry.Api.Identity, cancellationToken))?.Operations ?? [] : [];
        return described with { Operations = [.. described.Operations.Select(Covered)] };

        CatalogueOperation Covered(CatalogueOperation operation)
        {
            var kept = before.FirstOrDefault(former => former.Key == operation.Key);
            return operation with { Mocked = Holds(imported, operation) ?? kept?.Mocked, Reviewed = Holds(reviewed, operation) ?? kept?.Reviewed };
        }
    }

    /// <summary>Whether one of these requests is of this operation; not told without them.</summary>
    private static bool? Holds(IReadOnlyList<ImportedExampleRequest>? requests, CatalogueOperation operation) =>
        requests?.Any(request => request.Operation == operation.Key);

    /// <summary>The requests of every example Microcks imported of the API; none when Microcks does not give them now.</summary>
    private async Task<IReadOnlyList<ImportedExampleRequest>?> ImportedRequestsAsync(ApiIdentity api, CancellationToken cancellationToken)
    {
        try
        {
            return await requests.RequestsOfAsync(api, cancellationToken);
        }
        catch (CatalogueMicrocksUnavailableException)
        // Stryker disable once Block : Stryker ends the mutated method with return default, the null this block returns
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
