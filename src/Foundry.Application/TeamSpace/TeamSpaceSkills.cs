using Foundry.Application.Shared.TeamContext;
using Foundry.Application.TeamSpace.Published;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;

namespace Foundry.Application.TeamSpace;

/// <summary>
/// The implementation of <see cref="ITeamSpaceSkills"/>: the skill files of the company and of the team space, read again on
/// every call and loaded as <see cref="TeamSkills"/> here, in Team context; a malformed file is refused naming it, never
/// failing the query (E4.1). Projects what it loaded to the published records. No entry point: the downstream adapter of
/// Test design calls it through the interface.
/// </summary>
public sealed class TeamSpaceSkills(ITeamSkillFilesGateway files) : ITeamSpaceSkills
{
    public IReadOnlyList<PublishedSkill> SkillsOf(TeamSpaceId teamSpaceId) =>
        [.. Loaded(teamSpaceId).Skills.Select(Published)];

    public IReadOnlyList<PublishedSkillRefusal> RefusalsOf(TeamSpaceId teamSpaceId) =>
        [.. Loaded(teamSpaceId).Refusals.Select(refusal => new PublishedSkillRefusal(refusal.Place.File, refusal.Defect.Reason))];

    private TeamSkills Loaded(TeamSpaceId teamSpaceId) => TeamSkills.Loaded(files.SkillsOf(teamSpaceId));

    private static PublishedSkill Published(TeamSkill skill) =>
        new(skill.Name.Value, skill.Description, skill.Instructions, skill.Citation());
}
