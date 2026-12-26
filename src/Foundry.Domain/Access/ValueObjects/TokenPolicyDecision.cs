namespace Foundry.Domain.Access;

/// <summary>One entry of the journal of the policy of the personal tokens (A6.2, principle 7): the policy it leaves, who decided it and when. Appended, never rewritten.</summary>
public sealed record TokenPolicyDecision(TokenPolicy Policy, RoleTrace Trace);
