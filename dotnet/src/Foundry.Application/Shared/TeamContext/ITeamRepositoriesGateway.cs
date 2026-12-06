using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;

namespace Foundry.Application.Shared.TeamContext;

/// <summary>
/// Gateway: reads the repositories a team space's settings allow (E1.1, E1.5, §11 Isolation); none when its settings name
/// none. Port of the Java <c>TeamRepositories</c>.
/// </summary>
public interface ITeamRepositoriesGateway
{
    AllowedRepositories Repositories(TeamSpaceId teamSpaceId);
}
