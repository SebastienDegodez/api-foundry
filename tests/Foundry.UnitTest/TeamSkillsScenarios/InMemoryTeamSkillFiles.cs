using Foundry.Application.Shared.TeamContext;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;

namespace Foundry.UnitTest.TeamSkillsScenarios;

/// <summary>
/// The skill files of the company and of each team space, in memory (internal gateway, in-memory by policy), each as the file
/// system adapter reads it: a <c>&lt;name&gt;/SKILL.md</c> with its front matter and instructions at a commit. It counts its
/// readings, so that a scenario sees a generation without AI read none. The files themselves (links, sizes, front matter,
/// commit) are proven by the file system tests.
/// </summary>
internal sealed class InMemoryTeamSkillFiles : ITeamSkillFilesGateway
{
    private readonly OrderedDictionary<string, SkillReading> company = [];
    private readonly OrderedDictionary<string, SkillReading> team = [];
    private readonly List<TeamSpaceId> readings = [];

    public void Company(string name, string? description, string instructions, SkillVersion version) =>
        company[name] = Reading(SkillScope.Company, name, description, instructions, version);

    public void Team(string name, string? description, string instructions, SkillVersion version) =>
        team[name] = Reading(SkillScope.Team, name, description, instructions, version);

    /// <summary>How many times the skills were read.</summary>
    public int Readings() => readings.Count;

    public ValueTask<IReadOnlyList<SkillReading>> SkillsOfAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
        ValueTask.FromResult(SkillsOf(teamSpaceId));

    public IReadOnlyList<SkillReading> SkillsOf(TeamSpaceId teamSpaceId)
    {
        readings.Add(teamSpaceId);
        return [.. company.Values, .. team.Values];
    }

    private static SkillReading Reading(SkillScope scope, string name, string? description, string instructions, SkillVersion version) =>
        new(
            new SkillSource(new SkillPlace(scope, ".foundry/skills/" + name + "/SKILL.md"), version),
            new SkillContent(new SkillHeading(name, description), instructions));
}
