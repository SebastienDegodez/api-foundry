using Foundry.Domain.Access;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Access;

/// <summary>
/// The APIs and the repositories the team spaces that authorised some pipelines have now (EP-007): an authorisation is worth nothing once
/// its team space lost the API or the repository.
/// </summary>
internal sealed record PipelineHoldings(IReadOnlyDictionary<TeamSpaceId, IReadOnlyList<ApiName>> Apis, IReadOnlyDictionary<RepositoryName, ApiOwner> Repositories)
{
    /// <summary>Whether the team space of this authorisation still owns the API, and still has the repository; a repository of no team is nobody's.</summary>
    internal bool Uphold(PipelineAccess access, PipelineGrant grant) =>
        Apis[grant.Space].Contains(access.Api) && Repositories[access.Repository].Teams.Contains(grant.Space);
}
