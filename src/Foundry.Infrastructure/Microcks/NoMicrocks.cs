using Foundry.Application.Design;
using Foundry.Application.Proposal;
using Foundry.Application.Shared.Design;
using Foundry.Domain.Design;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.Microcks;

/// <summary>
/// No Microcks configured (<c>foundry.microcks.url</c> unset): its APIs cannot be read, so every read is
/// <see cref="MicrocksUnavailableException"/>; the other contract sources do not depend on it.
/// </summary>
public sealed class NoMicrocks : IMicrocksContractsGateway, IMicrocksServicesGateway, IMicrocksExamplesGateway
{
    public IReadOnlyList<ImportedApi> ServedApis() => throw new MicrocksUnavailableException();

    public IReadOnlyList<ImportedApi> ImportedApis() => throw new MicrocksUnavailableException();

    public ContractDocument? ContractOf(ApiIdentity api) => throw new MicrocksUnavailableException();

    public MicrocksService? ServiceOf(ApiIdentity api) => throw new MicrocksUnavailableException();

    public ValueTask<IReadOnlyList<ImportedApi>> ServedApisAsync(CancellationToken cancellationToken) =>
        ValueTask.FromException<IReadOnlyList<ImportedApi>>(new MicrocksUnavailableException());

    public ValueTask<IReadOnlyList<ImportedApi>> ImportedApisAsync(CancellationToken cancellationToken) =>
        ValueTask.FromException<IReadOnlyList<ImportedApi>>(new MicrocksUnavailableException());

    public ValueTask<ContractDocument?> ContractOfAsync(ApiIdentity api, CancellationToken cancellationToken) =>
        ValueTask.FromException<ContractDocument?>(new MicrocksUnavailableException());

    public ValueTask<MicrocksService?> ServiceOfAsync(ApiIdentity api, CancellationToken cancellationToken) =>
        ValueTask.FromException<MicrocksService?>(new MicrocksUnavailableException());

    public ValueTask<IReadOnlyList<ApiVersion>> VersionsOfAsync(ApiName api, CancellationToken cancellationToken) =>
        ValueTask.FromException<IReadOnlyList<ApiVersion>>(new MicrocksUnavailableException());

    public ValueTask<MicrocksExamples> ExamplesOfAsync(ApiIdentity api, CancellationToken cancellationToken) =>
        ValueTask.FromException<MicrocksExamples>(new MicrocksUnavailableException());

    public IReadOnlyList<ApiVersion> VersionsOf(ApiName api) => throw new MicrocksUnavailableException();

    public MicrocksExamples ExamplesOf(ApiIdentity api) => throw new MicrocksUnavailableException();
}
