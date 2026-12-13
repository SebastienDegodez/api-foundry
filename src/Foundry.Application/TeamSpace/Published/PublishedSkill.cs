namespace Foundry.Application.TeamSpace.Published;

/// <summary>
/// A skill or an agent a team space applies through its AI (E4.1), as the published query gives it: its name, its
/// description, its instructions and the citation an AI answer naming it carries (<c>&lt;name&gt;@&lt;commit&gt;</c>).
/// </summary>
public sealed record PublishedSkill(string Name, string Description, string Instructions, string Citation);
