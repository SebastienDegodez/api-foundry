namespace Foundry.Domain.TeamContext;

/// <summary>One entry of the journal of the repositories of the team spaces (A2.8): what was done, by whom and when. Appended, never rewritten.</summary>
public sealed record RepositoryDecision(RepositoryChange Change, RepositoryTrace Trace);
