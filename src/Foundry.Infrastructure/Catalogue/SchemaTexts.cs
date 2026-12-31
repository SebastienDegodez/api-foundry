using Foundry.Application.Catalogue;
using Foundry.Application.Design;
using Foundry.Application.Design.Published;
using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.Catalogue;

/// <summary>Adapter of <see cref="ISchemaTextsGateway"/>: asks the published queries of Test design the GraphQL schema and the <c>.proto</c> file Microcks holds.</summary>
internal sealed class SchemaTexts(IDesignGraphQl graphQl, IDesignGrpc grpc) : ISchemaTextsGateway
{
    public ValueTask<ImportedContractText?> SchemaOfAsync(ApiIdentity api, CancellationToken cancellationToken) => AskedAsync(async () =>
        await graphQl.SchemaOfAsync(api, cancellationToken) is { } held ? new ImportedContractText(held.Artifact, held.Content) : null);

    public ValueTask<ImportedContractText?> ProtoOfAsync(ApiIdentity api, CancellationToken cancellationToken) => AskedAsync(async () =>
        (await grpc.ServiceOfAsync(api, cancellationToken))?.Proto is { } held ? new ImportedContractText(api.Name.Value, held) : null);

    /// <summary>Microcks not answering is the catalogue's <see cref="CatalogueContractUnavailableException"/>.</summary>
    private static async ValueTask<ImportedContractText?> AskedAsync(Func<Task<ImportedContractText?>> asked)
    {
        try
        {
            return await asked();
        }
        catch (MicrocksUnavailableException unavailable)
        {
            throw new CatalogueContractUnavailableException(unavailable);
        }
    }
}
