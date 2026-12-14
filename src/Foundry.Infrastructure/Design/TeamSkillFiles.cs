using Foundry.Application.Design;
using Foundry.Application.TeamSpace.Published;
using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.Design;

/// <summary>
/// Test design's port <see cref="ITeamSkills"/> answered by Team context's published query <see cref="ITeamSpaceSkills"/>
/// (E4.1): the read is delegated to it once, and its published records are translated to Test design's own (ACL).
/// </summary>
public sealed class TeamSkillFiles(ITeamSpaceSkills skills) : ITeamSkills
{
    public AiSkills Of(TeamSpaceId teamSpaceId) => Translated(skills.SkillsOf(teamSpaceId));

    public async ValueTask<AiSkills> OfAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
        Translated(await skills.SkillsOfAsync(teamSpaceId, cancellationToken));

    private static AiSkills Translated(PublishedSkills published) =>
        new(
            [.. published.Skills.Select(skill => new AiSkill(skill.Name, skill.Description, skill.Instructions, skill.Citation))],
            [.. published.Refusals.Select(refusal => new AiSkillRefusal(refusal.File, refusal.Reason))]);
}
