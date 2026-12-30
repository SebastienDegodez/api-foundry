using Foundry.Application.Design.Published;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Design;

/// <summary>
/// The implementation of <see cref="IDesignOwnedApis"/>: the APIs Microcks holds with their owner, read through
/// <see cref="IOwnedApis"/>, as plain records. No entry point: the adapters of the other contexts call it through the
/// interface, the composition root registers it.
/// </summary>
public sealed class OwnedApisOfDesign(IContractOwners owned) : IDesignContractOwners
{
    public async ValueTask<IReadOnlyList<PublishedOwnedApi>> ImportedAsync(CancellationToken cancellationToken) =>
        [.. (await owned.ImportedAsync(cancellationToken)).Select(Published)];

    public async ValueTask<IReadOnlyList<PublishedOwnedApi>> ServedAsync(CancellationToken cancellationToken) =>
        [.. (await owned.ServedAsync(cancellationToken)).Select(Published)];

    public ValueTask<ApiOwner> OfRepositoryAsync(RepositoryName repository, CancellationToken cancellationToken) =>
        owned.OfRepositoryAsync(repository, cancellationToken);

    public ValueTask<AssignedApis> AssignedAsync(CancellationToken cancellationToken) => owned.AssignedAsync(cancellationToken);

    private static PublishedOwnedApi Published(OwnedApi api) =>
        new(api.Api, api.Owner, api.Labels, ProtocolOf(api.Protocol), api.ImportedAt, api.BoundRepositories)
        {
            ContractFiles = api.ContractFiles,
            ReadRepositories = api.ReadRepositories,
            UnlinkedRepositories = api.UnlinkedRepositories,
        };

    private static PublishedApiProtocol ProtocolOf(ImportedApiProtocol protocol) => protocol switch
    {
        ImportedApiProtocol.Events => PublishedApiProtocol.Events,
        ImportedApiProtocol.GraphQl => PublishedApiProtocol.GraphQl,
        ImportedApiProtocol.Grpc => PublishedApiProtocol.Grpc,
        _ => PublishedApiProtocol.Rest,
    };
}
