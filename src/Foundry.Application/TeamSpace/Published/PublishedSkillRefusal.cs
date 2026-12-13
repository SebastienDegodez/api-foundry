namespace Foundry.Application.TeamSpace.Published;

/// <summary>A skill file refused for the team space (E4.1): the file it names and the code of the defect that refuses it.</summary>
public sealed record PublishedSkillRefusal(string File, string Reason);
