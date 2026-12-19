namespace Foundry.Application.TeamSpace;

/// <summary>
/// Query: the team context an agent reads (FR-203, FR-205): the team the agent asks for, none for the one the person
/// consented it for. The use case reads the consented team space and the person's team spaces from their rights.
/// </summary>
public sealed record ReadTeamContextQuery(string? Asked);
