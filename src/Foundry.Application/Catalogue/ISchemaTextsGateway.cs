using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>Port: the text of the schema of a GraphQL API, as Microcks holds it, read when a person downloads it.</summary>
public interface IGraphQlSchemaTextsGateway
{
    /// <summary>None when Microcks holds none. Refused with <see cref="CatalogueContractUnavailableException"/> when Microcks does not answer.</summary>
    ValueTask<ImportedContractText?> SchemaOfAsync(ApiIdentity api, CancellationToken cancellationToken);
}
