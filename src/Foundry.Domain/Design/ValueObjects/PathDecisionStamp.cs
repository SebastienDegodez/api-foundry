namespace Foundry.Domain.Design;

/// <summary>Who took a path decision and when (E2.12, §11 Audit).</summary>
public sealed record PathDecisionStamp(Decider Decider, DateTimeOffset DecidedAt);
