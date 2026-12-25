namespace Foundry.Application.TeamSpace;

/// <summary>Query: the repositories of a team space, by its identifier as it was asked, and the decisions about them (A2.8).</summary>
public sealed record ListSpaceRepositoriesQuery(string? Space);
