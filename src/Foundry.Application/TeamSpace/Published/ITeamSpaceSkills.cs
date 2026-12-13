using Foundry.Domain.SharedKernel;

namespace Foundry.Application.TeamSpace.Published;

/// <summary>
/// Published query interface of the skills and agents a team space applies through its AI (E4.1): the company's and the
/// team space's skill files, each well formed one loaded, the malformed ones refused naming their file. Synchronous while the
/// downstream port it serves is (Test design's <c>ITeamSkills</c>). Implemented by TeamSpaceSkills of Team context.
/// </summary>
public interface ITeamSpaceSkills
{
    /// <summary>The skills and agents of the team space, the company's first (E4.1).</summary>
    IReadOnlyList<PublishedSkill> SkillsOf(TeamSpaceId teamSpaceId);

    /// <summary>The skill files refused for the team space, each naming its file and its reason (E4.1).</summary>
    IReadOnlyList<PublishedSkillRefusal> RefusalsOf(TeamSpaceId teamSpaceId);
}
