using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Design;

/// <summary>
/// Port: the skills and agents a team space applies through its AI (E4.1), read by Test design's AI gap filling and example
/// generation. Test design reads no skill file itself: the composition root answers it from Team context's published query
/// <c>ITeamSpaceSkills</c>, translated to <see cref="AiSkills"/>. Holds only the read Test design makes.
/// </summary>
public interface ITeamSkills
{
    AiSkills Of(TeamSpaceId teamSpaceId);

    /// <summary>The async twin of <see cref="Of"/>: the same skills, read without blocking.</summary>
    ValueTask<AiSkills> OfAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken);
}

/// <summary>The skills sent to the AI and the skill files refused, as Test design reads them (E4.1).</summary>
public sealed record AiSkills(IReadOnlyList<AiSkill> Skills, IReadOnlyList<AiSkillRefusal> Refusals);

/// <summary>A skill as the AI is asked with it: its name, description and instructions, and the citation of an answer naming it.</summary>
public sealed record AiSkill(string Name, string Description, string Instructions, string Citation);

/// <summary>A skill file refused: the file it names and the code of the defect that refuses it.</summary>
public sealed record AiSkillRefusal(string File, string Reason);
