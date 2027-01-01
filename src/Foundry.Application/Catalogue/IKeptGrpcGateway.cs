using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>
/// Port: the contract of a gRPC service the last pass of the projection kept beside its methods, and apart from them: the pages of the
/// internal portal, the Markdown an agent reads and the search of the internal catalogue read it, never a view written for the partners or the public.
/// </summary>
public interface IKeptGrpcGateway
{
    /// <summary>The contract kept for this version of the service; none when none was, or when its methods were kept before the contracts were.</summary>
    Task<CatalogueGrpc?> GrpcOfAsync(ApiIdentity api, CancellationToken cancellationToken);
}
