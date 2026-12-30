using Foundry.Application.Catalogue;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Catalogue;

namespace Foundry.UnitTest.Catalogue;

/// <summary>What the search of the catalogue reads: these operations, and these channels, none when the test keeps none.</summary>
internal static class SearchedIn
{
    internal static ISearchedApisSources Of(IKeptApiOperationsGateway operations, IKeptEventChannelsGateway? channels = null) =>
        new SearchedApisSources(operations, channels ?? new NoChannels());

    private sealed class NoChannels : IKeptEventChannelsGateway
    {
        public Task<CatalogueChannels?> ChannelsOfAsync(ApiIdentity api, CancellationToken cancellationToken) => Task.FromResult<CatalogueChannels?>(null);
    }
}
