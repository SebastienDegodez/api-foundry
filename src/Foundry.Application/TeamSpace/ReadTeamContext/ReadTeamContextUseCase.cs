using Foundry.Application.Shared;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;
using static Foundry.Application.TeamSpace.TeamContextViewModel;

namespace Foundry.Application.TeamSpace;

/// <summary>
/// Handles <see cref="ReadTeamContextQuery"/> (FR-203, FR-205, NFR-02): the team context of the space the person
/// consented the agent for, while they still belong to it, and of no other (<see cref="AgentConsent"/>), in one answer: the
/// dictionaries and the memory files of its <c>.foundry/</c> folder (one whose field names a credential flagged, its values
/// masked, NFR-04), its rules (<c>.foundry/rules/audit.yaml</c>) and the skills and agents it applies (the company's and its
/// own, as a generation reads them). A skill or agent refused is left out, without its refusal; a dictionary or a memory
/// file that cannot be read is not left out: its refusal answers the whole call. Only
/// that team space's folder is read (§11 Isolation); nothing is written. The consented team space and the person's team
/// spaces are their rights (<see cref="IUserAuthorization"/>), never what the caller says.
/// </summary>
public sealed class ReadTeamContextUseCase(ITeamFolderGateway folder, ITeamAuditRulesGateway rules, ITeamSkillFilesGateway skills, IUserAuthorization authorization)
{
    public async Task<TeamContextViewModel> HandleAsync(ReadTeamContextQuery query, CancellationToken cancellationToken)
    {
        var consent = new AgentConsent(authorization.ConsentedTeamSpace(), authorization.TeamSpaces());
        var readable = consent.Readable().Select(team => team.Value).ToValueList();
        return consent.Opens(query.Asked) is { } team
            ? new TeamContextViewModel(readable, await ContextAsync(team, cancellationToken))
            : new TeamContextViewModel(readable, null);
    }

    private async Task<Context> ContextAsync(TeamSpaceId team, CancellationToken cancellationToken) => new(
        team.Value,
        (await folder.ReadDictionariesAsync(team, cancellationToken)).Select(Written).ToValueList(),
        (await folder.ReadMemoryAsync(team, cancellationToken)).Select(Written).ToValueList(),
        await rules.ReadAsync(team, cancellationToken) is { } choices
            ? new Rules(choices.Version, choices.Sets.ToValueList(), choices.Levels.Select(level => new RuleLevel(level.Key, level.Value)).ToValueList())
            : null,
        TeamSkills.Loaded(await skills.SkillsOfAsync(team, cancellationToken)).Skills.Select(Written).ToValueList());

    private static Values Written(TeamDictionary dictionary) =>
        new(dictionary.Name.Value, dictionary.Field, dictionary.DisclosedValues().ToValueList(), dictionary.NamesCredential());

    private static Skill Written(TeamSkill skill) => new(
        skill.Name.Value,
        skill.Place.Kind().ToString().ToLowerInvariant(),
        skill.Place.Scope.ToString().ToLowerInvariant(),
        skill.Description,
        skill.Instructions);
}
