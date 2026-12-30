using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>An API of the catalogue in its version in force, and the repositories bound to its team that may propose its next version (FR-301).</summary>
public sealed record BoundApi(ApiIdentity InForce, IReadOnlyList<RepositoryName> Repositories)
{
    /// <summary>Whether it is an Events API, whose contract is an AsyncAPI one.</summary>
    public bool ServesEvents { get; init; }

    /// <summary>Whether it is a GraphQL API, whose contract is a schema.</summary>
    public bool ServesGraphQl { get; init; }

    /// <summary>Whether it is a gRPC service, whose contract is its <c>.proto</c> files.</summary>
    public bool ServesGrpc { get; init; }
}
