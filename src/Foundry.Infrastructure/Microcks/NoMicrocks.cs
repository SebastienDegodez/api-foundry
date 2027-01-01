using Foundry.Application.Design.Published;
using Foundry.Application.Design;
using Foundry.Application.Proposal;
using Foundry.Domain.Design;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.Microcks;

/// <summary>
/// No Microcks configured (<c>foundry.microcks.url</c> unset): its APIs cannot be read, so every read is
/// <see cref="MicrocksUnavailableException"/>; the other contract sources do not depend on it.
/// </summary>
internal sealed class NoMicrocks : IMicrocksContractsGateway, IMicrocksServicesGateway, IMicrocksExamplesGateway, IMicrocksExampleRequestsGateway, IMicrocksEventOperationsGateway, IMicrocksEventContractsGateway, IMicrocksEventMocksGateway, IMicrocksGraphQlGateway, IMicrocksGrpcGateway
{
    public ValueTask<IReadOnlyList<ImportedApi>> ServedApisAsync(CancellationToken cancellationToken) =>
        ValueTask.FromException<IReadOnlyList<ImportedApi>>(NotConfigured());

    public ValueTask<IReadOnlyList<ImportedApi>> ImportedApisAsync(CancellationToken cancellationToken) =>
        ValueTask.FromException<IReadOnlyList<ImportedApi>>(NotConfigured());

    public ValueTask<ContractDocument?> ContractOfAsync(ApiIdentity api, CancellationToken cancellationToken) =>
        ValueTask.FromException<ContractDocument?>(NotConfigured());

    public ValueTask<MicrocksService?> ServiceOfAsync(ApiIdentity api, CancellationToken cancellationToken) =>
        ValueTask.FromException<MicrocksService?>(NotConfigured());

    public ValueTask<IReadOnlyList<ApiVersion>> VersionsOfAsync(ApiName api, CancellationToken cancellationToken) =>
        ValueTask.FromException<IReadOnlyList<ApiVersion>>(NotConfigured());

    public ValueTask<MicrocksExamples> ExamplesOfAsync(ApiIdentity api, CancellationToken cancellationToken) =>
        ValueTask.FromException<MicrocksExamples>(NotConfigured());

    public ValueTask<IReadOnlyList<ImportedExampleMessage>> RequestsOfAsync(ApiIdentity api, CancellationToken cancellationToken) =>
        ValueTask.FromException<IReadOnlyList<ImportedExampleMessage>>(NotConfigured());

    public ValueTask<IReadOnlyList<string>> EventOperationsOfAsync(ApiIdentity api, CancellationToken cancellationToken) =>
        ValueTask.FromException<IReadOnlyList<string>>(NotConfigured());

    public ValueTask<EventMocks?> MocksOfAsync(ApiIdentity api, CancellationToken cancellationToken) =>
        ValueTask.FromException<EventMocks?>(NotConfigured());

    public ValueTask<ContractDocument?> EventContractOfAsync(ApiIdentity api, CancellationToken cancellationToken) =>
        ValueTask.FromException<ContractDocument?>(NotConfigured());

    public ValueTask<IReadOnlyList<string>> GraphQlOperationsOfAsync(ApiIdentity api, CancellationToken cancellationToken) =>
        ValueTask.FromException<IReadOnlyList<string>>(NotConfigured());

    public ValueTask<ContractDocument?> GraphQlSchemaOfAsync(ApiIdentity api, CancellationToken cancellationToken) =>
        ValueTask.FromException<ContractDocument?>(NotConfigured());

    public ValueTask<IReadOnlyList<GraphQlOperationMock>?> GraphQlMocksOfAsync(ApiIdentity api, CancellationToken cancellationToken) =>
        ValueTask.FromException<IReadOnlyList<GraphQlOperationMock>?>(NotConfigured());

    public ValueTask<PublishedGrpcService?> GrpcServiceOfAsync(ApiIdentity api, CancellationToken cancellationToken) =>
        ValueTask.FromException<PublishedGrpcService?>(NotConfigured());

    public ValueTask<IReadOnlyList<GrpcMethodMock>?> GrpcMocksOfAsync(ApiIdentity api, string? descriptor, CancellationToken cancellationToken) =>
        ValueTask.FromException<IReadOnlyList<GrpcMethodMock>?>(NotConfigured());

    private static MicrocksUnavailableException NotConfigured() => new() { Configured = false };
}
