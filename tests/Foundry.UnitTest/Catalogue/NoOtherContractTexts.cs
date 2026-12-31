using Foundry.Application.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.UnitTest.Catalogue;

/// <summary>The AsyncAPI contracts and the GraphQL schemas of a test about another protocol: Microcks holds none.</summary>
internal sealed class NoOtherContractTexts : IEventContractTextsGateway, IGraphQlSchemaTextsGateway
{
    public ValueTask<ImportedContractText?> EventContractOfAsync(ApiIdentity api, CancellationToken cancellationToken) => ValueTask.FromResult<ImportedContractText?>(null);

    public ValueTask<ImportedContractText?> SchemaOfAsync(ApiIdentity api, CancellationToken cancellationToken) => ValueTask.FromResult<ImportedContractText?>(null);
}
