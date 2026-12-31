using Foundry.Application.Shared;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>
/// Handles <see cref="ProjectApiOperationsCommand"/> (FR-103), after <see cref="ProjectCatalogueUseCase"/> in the same pass:
/// for each REST API of the catalogue the pass kept, whatever its owner, the text of its contract read from Microcks and its
/// operations described, both through <see cref="IApiContractTextsGateway"/>, kept for its version by
/// <see cref="IApiOperationsStoreGateway"/>. An API whose contract cannot be described (none in Microcks, a text that
/// cannot be read or is no OpenAPI 3.x document, Microcks not answering for it) keeps the operations kept before, and the
/// others are described; the text that cannot be described is kept apart, for its score to say so. A GraphQL API keeps the queries and
/// the mutations Microcks serves for it, each named by its verb then its name, with its schema; a gRPC service the methods Microcks serves for it, with its contract; an
/// Events API keeps the operations Microcks serves for it, each named by its direction then its channel, without field
/// (EP-001-S24), with the text of its AsyncAPI contract, which is scored. Beside its operations, each API keeps their traffic counted in the window that ends at the pass, read
/// through <see cref="IOperationTrafficGateway"/> and dated by the pass (EP-001-S11): an API whose operations are kept as
/// before keeps their counts and their date as before, so that they grow stale. Beside its operations, each API keeps the
/// request of each of its reviewed examples Microcks imported, read through <see cref="IExampleRequestsGateway"/>, which
/// pre-fills the trial of the page of its operation (EP-001-S08), and each operation whether Microcks holds an example of it,
/// whoever wrote it, so that its mock answers, and whether it holds a reviewed one, with the last comparison
/// of the contract with its traffic and with the version before it (<see cref="ApiInPass"/>); and the text of its contract, from which the mocks of the
/// partners are written (FR-604). Whatever fails for one API, the others are kept, and the failures are thrown together at the end
/// (<see cref="OperationsNotKeptException"/>).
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
        await EachApi.DoAsync(
            kept.Entries,
            entry => KeepAsync(new ApiInPass(entry, kept.LastChangeOf(entry.Api.Identity.Name)), kept.ProjectedAt, counted.GetValueOrDefault(entry.Api.Identity), cancellationToken),
            (entry, reason) => new OperationsNotKeptException(entry.Api.Identity.Name, reason));
    }

    /// <summary>What the pass keeps of the API, by its protocol; nothing for another one.</summary>
    private Task KeepAsync(ApiInPass read, DateTimeOffset pass, ObservedApiTraffic? observed, CancellationToken cancellationToken) => read.Entry.Api switch
    {
        var api when api.HasOpenApiContract() => DescribeAsync(read, pass, observed, cancellationToken),
        var api when api.ServesEvents() => ListServedAsync(api.Identity, contracts.EventOperationsAsync, pass, cancellationToken),
        var api when api.ServesGraphQl() => ListServedAsync(api.Identity, contracts.GraphQlOperationsAsync, pass, cancellationToken),
        var api when api.ServesGrpc() => ListServedAsync(api.Identity, contracts.GrpcOperationsAsync, pass, cancellationToken),
        _ => Task.CompletedTask,
    };

    /// <summary>
    /// The operations Microcks serves for an Events API, a GraphQL one or a gRPC service, kept for its version without traffic nor example (EP-001-S24); those
    /// kept before when Microcks serves none or does not answer.
    /// </summary>
    private async Task ListServedAsync(
        ApiIdentity api, Func<ApiIdentity, CancellationToken, ValueTask<CatalogueOperationDescription?>> read, DateTimeOffset pass, CancellationToken cancellationToken)
    {
        if (await ServedAsync(api, read, cancellationToken) is { } described)
        {
            await operations.WriteAsync(api, described, OperationsTraffic.Of(pass, described, null), [], cancellationToken);
        }
    }

    /// <summary>The operations Microcks serves for the API; none when it cannot be read now.</summary>
    private static async Task<CatalogueOperationDescription?> ServedAsync(
        ApiIdentity api, Func<ApiIdentity, CancellationToken, ValueTask<CatalogueOperationDescription?>> read, CancellationToken cancellationToken)
    {
        try
        {
            return await read(api, cancellationToken);
        }
        catch (CatalogueContractUnavailableException)
        // Stryker disable once Block : Stryker ends the mutated method with return default, the null this block returns
        {
            return null;
        }
    }

    private async Task DescribeAsync(ApiInPass read, DateTimeOffset pass, ObservedApiTraffic? observed, CancellationToken cancellationToken)
    {
        var (entry, api) = (read.Entry, read.Entry.Api.Identity);
        if (await TextOfAsync(api, cancellationToken) is not { } text)
        {
            return;
        }

        if (await contracts.OperationsAsync(text.Content, cancellationToken) is not { } described)
        {
            await operations.KeepUndescribedAsync(api, text.Content, cancellationToken);
        }
        else
        {
            var imported = await ImportedRequestsAsync(api, cancellationToken);
            // Those kept before when Microcks does not give them now; never one the team's rule accepted.
            var reviewed = imported?.Where(request => entry.Examples.HasReviewed(request.ExampleOf())).ToList()
                ?? await operations.ExampleRequestsOfAsync(api, cancellationToken);
            // The write of the operations of an API is its one write: it takes the stop token, refuses a stop of the host before it writes, and ends the pass.
            await operations.WriteAsync(api, read.Told(described, imported, await operations.ReadAsync(api, cancellationToken)) with { Text = text.Content }, OperationsTraffic.Of(pass, described, observed), reviewed, cancellationToken);
        }
    }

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
