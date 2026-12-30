using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>
/// Port: the schema of a GraphQL API the last pass of the projection kept beside its operations, and apart from them: the pages, the search and the Markdown of
/// the internal portal read it, never a view written for the partners or the public.
/// </summary>
public interface IKeptGraphQlGateway
{
    /// <summary>The schema kept for this version of the API; none when none was, or when its operations were kept before the schemas were.</summary>
    Task<CatalogueGraphQl?> GraphQlOfAsync(ApiIdentity api, CancellationToken cancellationToken);
}
