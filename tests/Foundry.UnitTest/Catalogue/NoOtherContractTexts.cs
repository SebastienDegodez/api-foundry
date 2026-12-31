using Foundry.Application.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.UnitTest.Catalogue;

/// <summary>The AsyncAPI contracts, the GraphQL schemas and the <c>.proto</c> files of a test about another protocol: Microcks holds none.</summary>
internal sealed class NoOtherContractTexts : IEventContractTextsGateway, ISchemaTextsGateway
{
    public ValueTask<ImportedContractText?> EventContractOfAsync(ApiIdentity api, CancellationToken cancellationToken) => ValueTask.FromResult<ImportedContractText?>(null);

    public ValueTask<ImportedContractText?> SchemaOfAsync(ApiIdentity api, CancellationToken cancellationToken) => ValueTask.FromResult<ImportedContractText?>(null);

    public ValueTask<ImportedContractText?> ProtoOfAsync(ApiIdentity api, CancellationToken cancellationToken) => ValueTask.FromResult<ImportedContractText?>(null);
}
