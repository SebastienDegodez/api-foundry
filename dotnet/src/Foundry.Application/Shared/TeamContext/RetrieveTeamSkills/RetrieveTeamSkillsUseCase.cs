using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;

namespace Foundry.Application.Shared.TeamContext;

/// <summary>
/// The skills and agents the team space applies through its AI (E4.1): the company's and the team space's skill files,
/// read again on every call, loaded as <see cref="TeamSkills"/>; a malformed file is refused naming it, never failing
/// the query. The Java <c>RetrieveTeamSkills</c> query only carried the team space.
/// </summary>
public sealed class RetrieveTeamSkillsUseCase(ITeamSkillFilesGateway files)
{
    public TeamSkills Retrieve(TeamSpaceId teamSpaceId) => TeamSkills.Loaded(files.SkillsOf(teamSpaceId));
}
