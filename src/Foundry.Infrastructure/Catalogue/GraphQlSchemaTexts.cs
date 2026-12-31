using Foundry.Application.Catalogue;
using Foundry.Application.Design;
using Foundry.Application.Design.Published;
using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.Catalogue;

/// <summary>Adapter of <see cref="IGraphQlSchemaTextsGateway"/>: asks the published query of Test design the GraphQL schema Microcks holds.</summary>
internal sealed class GraphQlSchemaTexts(IDesignGraphQl design) : IGraphQlSchemaTextsGateway
{
    /// <summary>Microcks not answering is the catalogue's <see cref="CatalogueContractUnavailableException"/>.</summary>
    public async ValueTask<ImportedContractText?> SchemaOfAsync(ApiIdentity api, CancellationToken cancellationToken)
    {
        try
        {
            return await design.SchemaOfAsync(api, cancellationToken) is { } held ? new ImportedContractText(held.Artifact, held.Content) : null;
        }
        catch (MicrocksUnavailableException unavailable)
        {
            throw new CatalogueContractUnavailableException(unavailable);
        }
    }
}
