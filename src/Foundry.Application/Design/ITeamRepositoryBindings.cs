using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Design;

/// <summary>
/// Port: whether the repositories an administrator bound to a team space cover a repository (E1.1, §11 Isolation, deny by
/// default). Answered by Team context's published query.
/// </summary>
public interface ITeamRepositoryBindings
{
    ValueTask<bool> CoversAsync(TeamSpaceId teamSpaceId, RepositoryName repository, CancellationToken cancellationToken);
}
