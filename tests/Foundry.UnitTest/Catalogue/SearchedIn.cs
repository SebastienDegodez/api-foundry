using Foundry.Application.Catalogue;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Catalogue;

namespace Foundry.UnitTest.Catalogue;

/// <summary>What the search of the catalogue reads: these operations, these channels this schema and this contract, none when the test keeps none.</summary>
internal static class SearchedIn
{
    internal static ISearchedApisSources Of(IKeptApiOperationsGateway operations, IKeptEventChannelsGateway? channels = null, IKeptGraphQlGateway? schemas = null, IKeptGrpcGateway? contracts = null) =>
        new SearchedApisSources(operations, channels ?? new Nothing(), schemas ?? new Nothing(), contracts ?? new Nothing());

    private sealed class Nothing : IKeptEventChannelsGateway, IKeptGraphQlGateway, IKeptGrpcGateway
    {
        public Task<CatalogueChannels?> ChannelsOfAsync(ApiIdentity api, CancellationToken cancellationToken) => Task.FromResult<CatalogueChannels?>(null);

        public Task<CatalogueGraphQl?> GraphQlOfAsync(ApiIdentity api, CancellationToken cancellationToken) => Task.FromResult<CatalogueGraphQl?>(null);

        public Task<CatalogueGrpc?> GrpcOfAsync(ApiIdentity api, CancellationToken cancellationToken) => Task.FromResult<CatalogueGrpc?>(null);
    }
}
