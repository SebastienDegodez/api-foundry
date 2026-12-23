namespace Foundry.Domain.Access;

/// <summary>Who decided a role, by the name of their identity, and when (principle 7 of the access PRD).</summary>
public sealed record RoleTrace(string Person, DateTimeOffset At);
