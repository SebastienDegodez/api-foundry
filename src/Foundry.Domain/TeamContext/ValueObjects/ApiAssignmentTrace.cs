namespace Foundry.Domain.TeamContext;

/// <summary>Who assigned an API or withdrew it, and when.</summary>
public sealed record ApiAssignmentTrace(string Person, DateTimeOffset At);
