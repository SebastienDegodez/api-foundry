namespace Foundry.Domain.Access;

/// <summary>One entry of the journal of the trusted forges (EP-007): what was done, by whom and when. Appended, never rewritten.</summary>
public sealed record ForgeTrustDecision(ForgeTrustChange Change, RoleTrace Trace);
