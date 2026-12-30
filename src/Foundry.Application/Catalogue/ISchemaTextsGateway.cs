using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>Port: the text of the schema of a GraphQL API or of the <c>.proto</c> file of a gRPC service, as Microcks holds it, read when a person downloads it.</summary>
public interface ISchemaTextsGateway
{
    /// <summary>The schema of the GraphQL API; none when Microcks holds none. Refused with <see cref="CatalogueContractUnavailableException"/> when Microcks does not answer.</summary>
    ValueTask<ImportedContractText?> SchemaOfAsync(ApiIdentity api, CancellationToken cancellationToken);

    /// <summary>The <c>.proto</c> file of the gRPC service; none when Microcks holds none. Refused as <see cref="SchemaOfAsync"/> is.</summary>
    ValueTask<ImportedContractText?> ProtoOfAsync(ApiIdentity api, CancellationToken cancellationToken);
}
