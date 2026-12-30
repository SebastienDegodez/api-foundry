using Foundry.Application.Catalogue;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Catalogue;

namespace Foundry.UnitTest.Catalogue;

/// <summary>What the search of the catalogue reads: these operations, these channels and this schema, none when the test keeps none.</summary>
internal static class SearchedIn
{
    internal static ISearchedApisSources Of(IKeptApiOperationsGateway operations, IKeptEventChannelsGateway? channels = null, IKeptGraphQlGateway? schemas = null) =>
        new SearchedApisSources(operations, channels ?? new Nothing(), schemas ?? new Nothing());

    private sealed class Nothing : IKeptEventChannelsGateway, IKeptGraphQlGateway
    {
        public Task<CatalogueChannels?> ChannelsOfAsync(ApiIdentity api, CancellationToken cancellationToken) => Task.FromResult<CatalogueChannels?>(null);

        public Task<CatalogueGraphQl?> GraphQlOfAsync(ApiIdentity api, CancellationToken cancellationToken) => Task.FromResult<CatalogueGraphQl?>(null);
    }
}
