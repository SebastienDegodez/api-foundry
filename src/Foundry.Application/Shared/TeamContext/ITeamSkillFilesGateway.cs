using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;

namespace Foundry.Application.Shared.TeamContext;

/// <summary>
/// Port: the skill and agent files of the company and of a team space (E4.1): the company's <c>.foundry/skills/</c>,
/// read by every team space, then the team space's own (§11 Isolation), each file with where it is, the commit its
/// folder is at and what it says, or as not readable. Read again at each call, so that a skill a pull request changed is
/// read at its new version.
/// </summary>
public interface ITeamSkillFilesGateway
{
    IReadOnlyList<SkillReading> SkillsOf(TeamSpaceId teamSpaceId);

    /// <summary>The async twin of <see cref="SkillsOf"/>: the same readings, read without blocking.</summary>
    ValueTask<IReadOnlyList<SkillReading>> SkillsOfAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken);

    /// <summary>No skill anywhere: an instance that reads no skill file.</summary>
    static ITeamSkillFilesGateway None() => new NoSkillFiles();

    private sealed class NoSkillFiles : ITeamSkillFilesGateway
    {
        public IReadOnlyList<SkillReading> SkillsOf(TeamSpaceId teamSpaceId) => [];

        public ValueTask<IReadOnlyList<SkillReading>> SkillsOfAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
            ValueTask.FromResult<IReadOnlyList<SkillReading>>([]);
    }
}
