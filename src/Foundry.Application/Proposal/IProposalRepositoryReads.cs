using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;

namespace Foundry.Application.Proposal;

/// <summary>
/// Port: the two reads Proposal's reach decision needs (§11 Isolation, E1.1): the repositories a team space's settings
/// name and the repositories an administrator bound to it. The rule is <see cref="AllowedRepositories.Reaches"/>, decided by
/// the use case. Answered by Team context's published query.
/// </summary>
public interface IProposalRepositoryReads
{
    /// <summary>The repositories, read without blocking.</summary>
    ValueTask<AllowedRepositories> SettingsOfAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken);

    ValueTask<BoundRepositories> BoundToAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken);
}
