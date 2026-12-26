namespace Foundry.Domain.Access;

/// <summary>What was done of which request.</summary>
public sealed record JoinChange(JoinStep Step, JoinRequest Request);
