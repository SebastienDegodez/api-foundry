using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;

namespace Foundry.Application.TeamSpace;

/// <summary>Port: the repositories bound to one team space, whether the settings of the instance write it or an administrator decided it (A2.8), read again on every call.</summary>
public interface ITeamBindings
{
    ValueTask<BoundRepositories> RepositoriesOfAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken);
}
