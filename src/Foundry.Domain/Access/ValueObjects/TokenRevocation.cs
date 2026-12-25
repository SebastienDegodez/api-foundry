namespace Foundry.Domain.Access;

/// <summary>Who revoked a personal token, by the name of their identity, and when (A6.4, principle 7 of the access PRD).</summary>
public sealed record TokenRevocation(string Person, DateTimeOffset At);
