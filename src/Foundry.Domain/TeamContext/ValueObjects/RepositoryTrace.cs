namespace Foundry.Domain.TeamContext;

/// <summary>Who attached or detached a repository, and when.</summary>
public sealed record RepositoryTrace(string Person, DateTimeOffset At);
