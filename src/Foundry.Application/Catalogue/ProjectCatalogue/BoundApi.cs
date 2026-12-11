using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>An API of the catalogue in its version in force, and the repositories bound to its team that may propose its next version (FR-301).</summary>
internal sealed record BoundApi(ApiIdentity InForce, IReadOnlyList<RepositoryName> Repositories);
