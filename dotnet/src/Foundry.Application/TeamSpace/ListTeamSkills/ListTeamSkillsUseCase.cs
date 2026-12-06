using Foundry.Application.Shared.TeamContext;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;

namespace Foundry.Application.TeamSpace;

/// <summary>
/// Lists the skills and agents of the team space for the Context screen (zone 5, E4.1): the same reading as a generation's,
/// the company's skill files and the caller's team space's only (§11 Isolation); the instructions are never listed. The
/// Java <c>ListTeamSkills</c> query only carried the team space.
/// </summary>
public sealed class ListTeamSkillsUseCase(ITeamSkillFilesGateway files)
{
    public TeamSkillListViewModel List(TeamSpaceId teamSpaceId)
    {
        var loaded = TeamSkills.Loaded(files.SkillsOf(teamSpaceId));
        return new TeamSkillListViewModel([.. loaded.Skills.Select(Listed)], [.. loaded.Refusals.Select(Refused)]);
    }

    private static TeamSkillListViewModel.ListedSkill Listed(TeamSkill skill) =>
        new(skill.Name.Value, From(skill.Place.Scope), skill.Place.Kind().ToString().ToLowerInvariant(), skill.Place.File, skill.Description, skill.Version.Commit);

    private static TeamSkillListViewModel.RefusedSkill Refused(SkillRefusal refusal) =>
        new(From(refusal.Place.Scope), refusal.Place.File, refusal.Defect.Reason);

    private static string From(SkillScope scope) => scope.ToString().ToLowerInvariant();
}
