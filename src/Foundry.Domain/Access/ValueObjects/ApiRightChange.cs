namespace Foundry.Domain.Access;

/// <summary>What a decision changes: the group or the person and the API, and the right given in place of the one they were given.</summary>
public sealed record ApiRightChange(HeldApi On, ApiRightReplacement Right);
