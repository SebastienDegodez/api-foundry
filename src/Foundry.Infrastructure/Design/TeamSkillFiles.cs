using Foundry.Application.Design;
using Foundry.Application.TeamSpace.Published;
using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.Design;

/// <summary>
/// Test design's port <see cref="ITeamSkills"/> answered by Team context's published query <see cref="ITeamSpaceSkills"/>
/// (E4.1): the read is delegated to it.
/// </summary>
public sealed class TeamSkillFiles(ITeamSpaceSkills skills) : ITeamSkills
{
    public TeamSkills Of(TeamSpaceId teamSpaceId) => skills.SkillsOf(teamSpaceId);
}
