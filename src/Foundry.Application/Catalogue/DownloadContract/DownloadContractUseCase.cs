using Foundry.Application.Shared;
using Foundry.Domain.Catalogue;

namespace Foundry.Application.Catalogue;

/// <summary>
/// Handles <see cref="DownloadContractQuery"/> (P1.3): the text of the contract in force of an API exactly as Microcks imported it, its
/// servers included, unlike the one a typed client is generated from. It may name internal addresses: only who sees the page of the API,
/// signed in, reads it. Refused with <see cref="ApiNotInCatalogueException"/> for an API the catalogue does not hold or that is private
/// to a team of which the caller is not, with <see cref="ApiWithoutOwnerException"/> for one no team owns, with
/// <see cref="ContractOnlyProposedException"/> for one whose contract is only proposed, from its traffic or by a pull request nobody merged, and with
/// <see cref="CatalogueContractUnavailableException"/> when Microcks holds no readable OpenAPI text of it, no AsyncAPI text of an Events API, no schema of a GraphQL one, or no <c>.proto</c> file of a gRPC service.
/// </summary>
public sealed class DownloadContractUseCase(
    IKeptCatalogueGateway catalogue, IApiContractTextsGateway texts, IEventContractTextsGateway events, ISchemaTextsGateway schemas, IUserAuthorization authorization)
{
    public async Task<DownloadedContract> HandleAsync(DownloadContractQuery query, CancellationToken cancellationToken)
    {
        var seen = await SeenCatalogue.ReadAsync(catalogue, authorization, cancellationToken);
        if (seen?.Entries.Named(query.Api) is not { } entry)
        {
            throw new ApiNotInCatalogueException(query.Api);
        }

        seen.RequireOwned(query.Api);
        var inForce = entry.Api.Identity with { Version = seen.LastVersionInForceOf(query.Api) ?? throw new ContractOnlyProposedException(query.Api) };
        if (entry.Api.ServesGraphQl())
        {
            var schema = await schemas.SchemaOfAsync(inForce, cancellationToken) ?? throw new CatalogueContractUnavailableException();
            return DownloadedContract.OfGraphQl(inForce, schema.Content);
        }

        if (entry.Api.ServesGrpc())
        {
            var proto = await schemas.ProtoOfAsync(inForce, cancellationToken) ?? throw new CatalogueContractUnavailableException();
            return DownloadedContract.OfProto(inForce, proto.Content);
        }

        var text = await (entry.Api.ServesEvents() ? events.EventContractOfAsync(inForce, cancellationToken) : texts.TextOfAsync(inForce, cancellationToken)) ?? throw new CatalogueContractUnavailableException();
        return DownloadedContract.Of(inForce, text.Content);
    }
}
