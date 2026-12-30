using Foundry.Application.Catalogue;
using Foundry.Application.Design;
using Foundry.Application.Design.Published;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.Catalogue;

/// <summary>
/// The contract Microcks holds of the version in force, the AsyncAPI one of an Events API, the schema of a GraphQL one and the <c>.proto</c> files of a gRPC service, as one text, included: asked of
/// the published queries of Test design once Microcks holds no OpenAPI one. Microcks not answering is the catalogue's
/// <see cref="CatalogueMicrocksUnavailableException"/>, for all.
/// </summary>
internal sealed class ImportedContractsOfEveryKind(IImportedContracts openApi, IDesignEventContracts events, IDesignGraphQl schemas, IDesignGrpc services) : IImportedContracts
{
    public async ValueTask<ContractDocument> InForceAsync(ApiIdentity api, CancellationToken cancellationToken)
    {
        try
        {
            return await openApi.InForceAsync(api, cancellationToken);
        }
        catch (CatalogueContractUnavailableException none)
        {
            return await OtherContractAsync(api, cancellationToken) ?? throw new CatalogueContractUnavailableException(none);
        }
    }

    private async ValueTask<ContractDocument?> OtherContractAsync(ApiIdentity api, CancellationToken cancellationToken)
    {
        try
        {
            return (await events.ContractOfAsync(api, cancellationToken) ?? await schemas.SchemaOfAsync(api, cancellationToken)) is { } held
                ? new ContractDocument(held.Artifact, held.Content)
                : Held(api, await services.ServiceOfAsync(api, cancellationToken));
        }
        catch (MicrocksUnavailableException unavailable)
        {
            throw new CatalogueMicrocksUnavailableException(unavailable);
        }
    }

    private static ContractDocument? Held(ApiIdentity api, PublishedGrpcService? service) => service?.Proto is { } proto
        ? new ContractDocument(api.Name.Value, new GrpcContractText(api.Name.Value, [proto, .. service.Imported]).Text())
        : null;
}
