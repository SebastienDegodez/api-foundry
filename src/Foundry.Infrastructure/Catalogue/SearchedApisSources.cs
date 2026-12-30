using Foundry.Application.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.Catalogue;

/// <summary>What the search of the internal catalogue reads of an API: its operations, and the channels kept apart from them. It forwards, and decides nothing.</summary>
internal sealed class SearchedApisSources(IKeptApiOperationsGateway operations, IKeptEventChannelsGateway channels) : ISearchedApisSources
{
    public Task<CatalogueOperationDescription?> OperationsOfAsync(ApiIdentity api, CancellationToken cancellationToken) => operations.ReadAsync(api, cancellationToken);

    public Task<CatalogueChannels?> ChannelsOfAsync(ApiIdentity api, CancellationToken cancellationToken) => channels.ChannelsOfAsync(api, cancellationToken);
}
