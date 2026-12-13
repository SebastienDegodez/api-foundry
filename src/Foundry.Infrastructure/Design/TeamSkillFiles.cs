using Foundry.Application.Design;
using Foundry.Application.TeamSpace.Published;
using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.Design;

/// <summary>
/// Test design's port <see cref="ITeamSkills"/> answered by Team context's published query <see cref="ITeamSpaceSkills"/>
/// (E4.1): the read is delegated to it, and its published records are translated to Test design's own (ACL).
/// </summary>
public sealed class TeamSkillFiles(ITeamSpaceSkills skills) : ITeamSkills
{
    public AiSkills Of(TeamSpaceId teamSpaceId) => new(
        [.. skills.SkillsOf(teamSpaceId).Select(skill => new AiSkill(skill.Name, skill.Description, skill.Instructions, skill.Citation))],
        [.. skills.RefusalsOf(teamSpaceId).Select(refusal => new AiSkillRefusal(refusal.File, refusal.Reason))]);
}
