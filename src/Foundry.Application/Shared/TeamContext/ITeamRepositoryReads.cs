using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;

namespace Foundry.Application.Shared.TeamContext;

/// <summary>
/// Port: the two reads a reach decision needs, each answered by its own source: the repositories a team space's settings
/// name and the repositories an administrator bound to it. The rule is <see cref="AllowedRepositories.Reaches"/>, decided by the
/// caller; the adapter only reads and delegates.
/// </summary>
public interface ITeamRepositoryReads
{
    AllowedRepositories SettingsOf(TeamSpaceId teamSpaceId);

    BoundRepositories BoundTo(TeamSpaceId teamSpaceId);
}
