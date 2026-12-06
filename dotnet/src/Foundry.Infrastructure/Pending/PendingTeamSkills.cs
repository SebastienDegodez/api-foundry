using Foundry.Application.Shared.TeamContext;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;

namespace Foundry.Infrastructure.Pending;

/// <summary>
/// Stands for the skill and agent files of the company and of each team space (Java's <c>FileSystemTeamSkills</c>, not
/// ported yet). Fails closed: the skills are never listed as absent, the call is <see cref="AdapterNotPortedException"/> (501).
/// </summary>
public sealed class PendingTeamSkills : ITeamSkillFilesGateway
{
    public IReadOnlyList<SkillReading> SkillsOf(TeamSpaceId teamSpaceId) => throw new AdapterNotPortedException("skill files");
}
