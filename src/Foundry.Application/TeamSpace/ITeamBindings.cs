using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;

namespace Foundry.Application.TeamSpace;

/// <summary>Port: the repositories the administrator bound to one team space.</summary>
public interface ITeamBindings
{
    BoundRepositories RepositoriesOf(TeamSpaceId teamSpaceId);
}
