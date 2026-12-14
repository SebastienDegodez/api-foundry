using Foundry.Domain.SharedKernel;

namespace Foundry.Application.TeamSpace.Published;

/// <summary>
/// Published query interface of the skills and agents a team space applies through its AI (E4.1): the company's and the
/// team space's skill files, each well formed one loaded, the malformed ones refused naming their file. Synchronous while the
/// downstream port it serves is (Test design's <c>ITeamSkills</c>). Implemented by TeamSpaceSkills of Team context.
/// </summary>
public interface ITeamSpaceSkills
{
    /// <summary>The skills and agents of the team space and the refused files, from one read of the skill files (E4.1).</summary>
    PublishedSkills SkillsOf(TeamSpaceId teamSpaceId);

    /// <summary>Async twin of <see cref="SkillsOf"/>.</summary>
    ValueTask<PublishedSkills> SkillsOfAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken);
}
