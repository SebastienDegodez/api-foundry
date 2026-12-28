using Foundry.Application.Shared;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;

namespace Foundry.Application.TeamSpace;

/// <summary>
/// Lists the skills and agents of the team space for the Context screen (zone 5, E4.1): the same reading as a generation's,
/// the company's skill files and the caller's team space's only (§11 Isolation); the instructions are never listed.
/// Only a member of the team space reads it (<see cref="NotATeamSpaceMemberException"/>).
/// </summary>
public sealed class ListTeamSkillsUseCase(ITeamSkillFilesGateway files, IUserAuthorization user)
{
    public async Task<TeamSkillListViewModel> ListAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken)
    {
        user.RequireTeamMember(teamSpaceId);
        var loaded = TeamSkills.Loaded(await files.SkillsOfAsync(teamSpaceId, cancellationToken));
        return new TeamSkillListViewModel([.. loaded.Skills.Select(Listed)], [.. loaded.Refusals.Select(Refused)]);
    }

    private static TeamSkillListViewModel.ListedSkill Listed(TeamSkill skill) =>
        new(skill.Name.Value, From(skill.Place.Scope), skill.Place.Kind().ToString().ToLowerInvariant(), skill.Place.File, skill.Description, skill.Version.Commit);

    private static TeamSkillListViewModel.RefusedSkill Refused(SkillRefusal refusal) =>
        new(From(refusal.Place.Scope), refusal.Place.File, refusal.Defect.Reason);

    private static string From(SkillScope scope) => scope.ToString().ToLowerInvariant();
}
