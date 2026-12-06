namespace Foundry.Domain.Design;

/// <summary>One observed call and its trail, compared with its contract (E2.9).</summary>
public sealed record ComparedCall(ObservedCall Call, CallTrail Trail);
