using Foundry.Application.Catalogue;
using Foundry.Application.ContractAudits.Published;
using Foundry.Application.Design;
using Foundry.Application.Design.Published;
using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.Catalogue;

/// <summary>
/// The same texts and operations, and those of a gRPC service: the methods Microcks serves, its contract and its examples, asked of the published query of
/// Test design, what the contract describes, asked of that of Contract governance.
/// </summary>
internal sealed class TextsWithGrpc(IApiContractTextsGateway texts, IDesignGrpc design, IContractGrpc contracts) : IApiContractTextsGateway
{
    public ValueTask<ImportedContractText?> TextOfAsync(ApiIdentity api, CancellationToken cancellationToken) => texts.TextOfAsync(api, cancellationToken);

    public ValueTask<CatalogueOperationDescription?> OperationsAsync(string content, CancellationToken cancellationToken) => texts.OperationsAsync(content, cancellationToken);

    public ValueTask<CatalogueOperationDescription?> EventOperationsAsync(ApiIdentity api, CancellationToken cancellationToken) => texts.EventOperationsAsync(api, cancellationToken);

    public ValueTask<CatalogueOperationDescription?> GraphQlOperationsAsync(ApiIdentity api, CancellationToken cancellationToken) => texts.GraphQlOperationsAsync(api, cancellationToken);

    /// <summary>Microcks not answering is the catalogue's <see cref="CatalogueContractUnavailableException"/>.</summary>
    public async ValueTask<CatalogueOperationDescription?> GrpcOperationsAsync(ApiIdentity api, CancellationToken cancellationToken)
    {
        try
        {
            return await design.ServiceOfAsync(api, cancellationToken) is { } service
                ? Held(api, service, await design.MocksOfAsync(api, service.Descriptor, cancellationToken))
                : null;
        }
        catch (MicrocksUnavailableException unavailable)
        {
            throw new CatalogueContractUnavailableException(unavailable);
        }
    }

    private CatalogueOperationDescription Held(ApiIdentity api, PublishedGrpcService service, IReadOnlyList<GrpcMethodMock>? mocks) => new([.. service.Methods.Select(name => new CatalogueOperation(name, null, null, []))])
    {
        GrpcProtoHeld = service.Proto is not null,
        Grpc = (Described(api, service) is { } described ? PublishedGrpc.Of(described) : CatalogueGrpc.Unreadable) with { Mocks = mocks is null ? null : PublishedGrpcMocks.Of(mocks) },
    };

    private ContractGrpc? Described(ApiIdentity api, PublishedGrpcService service) => service.Descriptor is { } descriptor
        ? contracts.Service(new GrpcContractSource(api.Name.Value, descriptor, [.. service.Proto is { } proto ? [proto] : Array.Empty<string>(), .. service.Imported]))
        : null;
}
