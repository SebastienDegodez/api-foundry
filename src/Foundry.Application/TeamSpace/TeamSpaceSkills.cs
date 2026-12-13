using Foundry.Application.Shared.TeamContext;
using Foundry.Application.TeamSpace.Published;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.TeamSpace;

/// <summary>
/// The implementation of <see cref="ITeamSpaceSkills"/>: the skill files of the company and of the team space, read again on
/// every call and loaded as <see cref="TeamSkills"/>; a malformed file is refused naming it, never failing the query (E4.1).
/// No entry point: the downstream adapter of Test design calls it through the interface.
/// </summary>
public sealed class TeamSpaceSkills(ITeamSkillFilesGateway files) : ITeamSpaceSkills
{
    public TeamSkills SkillsOf(TeamSpaceId teamSpaceId) => TeamSkills.Loaded(files.SkillsOf(teamSpaceId));
}
