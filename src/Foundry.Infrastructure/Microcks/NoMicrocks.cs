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
        ValueTask.FromException<IReadOnlyList<ImportedApi>>(new MicrocksUnavailableException());

    public ValueTask<IReadOnlyList<ImportedApi>> ImportedApisAsync(CancellationToken cancellationToken) =>
        ValueTask.FromException<IReadOnlyList<ImportedApi>>(new MicrocksUnavailableException { Configured = false });

    public ValueTask<ContractDocument?> ContractOfAsync(ApiIdentity api, CancellationToken cancellationToken) =>
        ValueTask.FromException<ContractDocument?>(new MicrocksUnavailableException());

    public ValueTask<MicrocksService?> ServiceOfAsync(ApiIdentity api, CancellationToken cancellationToken) =>
        ValueTask.FromException<MicrocksService?>(new MicrocksUnavailableException());

    public ValueTask<IReadOnlyList<ApiVersion>> VersionsOfAsync(ApiName api, CancellationToken cancellationToken) =>
        ValueTask.FromException<IReadOnlyList<ApiVersion>>(new MicrocksUnavailableException());

    public ValueTask<MicrocksExamples> ExamplesOfAsync(ApiIdentity api, CancellationToken cancellationToken) =>
        ValueTask.FromException<MicrocksExamples>(new MicrocksUnavailableException());

    public ValueTask<IReadOnlyList<ImportedExampleMessage>> RequestsOfAsync(ApiIdentity api, CancellationToken cancellationToken) =>
        ValueTask.FromException<IReadOnlyList<ImportedExampleMessage>>(new MicrocksUnavailableException());

    public ValueTask<IReadOnlyList<string>> EventOperationsOfAsync(ApiIdentity api, CancellationToken cancellationToken) =>
        ValueTask.FromException<IReadOnlyList<string>>(new MicrocksUnavailableException());

    public ValueTask<EventMocks?> MocksOfAsync(ApiIdentity api, CancellationToken cancellationToken) =>
        ValueTask.FromException<EventMocks?>(new MicrocksUnavailableException());

    public ValueTask<ContractDocument?> EventContractOfAsync(ApiIdentity api, CancellationToken cancellationToken) =>
        ValueTask.FromException<ContractDocument?>(new MicrocksUnavailableException());

    public ValueTask<IReadOnlyList<string>> GraphQlOperationsOfAsync(ApiIdentity api, CancellationToken cancellationToken) =>
        ValueTask.FromException<IReadOnlyList<string>>(new MicrocksUnavailableException());

    public ValueTask<ContractDocument?> GraphQlSchemaOfAsync(ApiIdentity api, CancellationToken cancellationToken) =>
        ValueTask.FromException<ContractDocument?>(new MicrocksUnavailableException());

    public ValueTask<IReadOnlyList<GraphQlOperationMock>?> GraphQlMocksOfAsync(ApiIdentity api, CancellationToken cancellationToken) =>
        ValueTask.FromException<IReadOnlyList<GraphQlOperationMock>?>(new MicrocksUnavailableException());

    public ValueTask<PublishedGrpcService?> GrpcServiceOfAsync(ApiIdentity api, CancellationToken cancellationToken) =>
        ValueTask.FromException<PublishedGrpcService?>(new MicrocksUnavailableException());

    public ValueTask<IReadOnlyList<GrpcMethodMock>?> GrpcMocksOfAsync(ApiIdentity api, string? descriptor, CancellationToken cancellationToken) =>
        ValueTask.FromException<IReadOnlyList<GrpcMethodMock>?>(new MicrocksUnavailableException());
}
