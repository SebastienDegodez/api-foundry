using Foundry.Application.Design;
using Foundry.Application.Shared.TeamContext;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;

namespace Foundry.Infrastructure.Design;

/// <summary>
/// Test design's port <see cref="ITeamSkills"/> answered by Team context's open host service
/// <see cref="RetrieveTeamSkillsUseCase"/> (E4.1): the read is delegated to it.
/// </summary>
public sealed class TeamSkillFiles(RetrieveTeamSkillsUseCase skills) : ITeamSkills
{
    public TeamSkills Of(TeamSpaceId teamSpaceId) => skills.Retrieve(teamSpaceId);
}
