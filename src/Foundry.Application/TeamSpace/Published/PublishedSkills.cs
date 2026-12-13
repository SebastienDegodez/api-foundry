namespace Foundry.Application.TeamSpace.Published;

/// <summary>
/// The skills and agents a team space applies through its AI, and the skill files refused, read from one load of the skill
/// files (E4.1): the company's first, then the team space's.
/// </summary>
public sealed record PublishedSkills(IReadOnlyList<PublishedSkill> Skills, IReadOnlyList<PublishedSkillRefusal> Refusals);
