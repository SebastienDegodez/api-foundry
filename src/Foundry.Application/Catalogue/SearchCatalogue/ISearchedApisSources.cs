using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>Port: what the search of the internal catalogue reads of an API to find it by what it holds.</summary>
public interface ISearchedApisSources
{
    /// <summary>The operations kept for this version of the API; none when none were.</summary>
    Task<CatalogueOperationDescription?> OperationsOfAsync(ApiIdentity api, CancellationToken cancellationToken);

    /// <summary>The channels kept for this version of an Events API; none when none were, or when its operations were kept before the channels were.</summary>
    Task<CatalogueChannels?> ChannelsOfAsync(ApiIdentity api, CancellationToken cancellationToken);

    /// <summary>The schema kept for this version of a GraphQL API; none when none was, or when its operations were kept before the schemas were.</summary>
    Task<CatalogueGraphQl?> GraphQlOfAsync(ApiIdentity api, CancellationToken cancellationToken);

    /// <summary>The contract kept for this version of a gRPC service; none when none was, or when its methods were kept before the contracts were.</summary>
    Task<CatalogueGrpc?> GrpcOfAsync(ApiIdentity api, CancellationToken cancellationToken);
}
