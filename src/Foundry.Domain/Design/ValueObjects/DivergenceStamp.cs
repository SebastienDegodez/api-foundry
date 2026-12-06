namespace Foundry.Domain.Design;

/// <summary>Who decided on a divergence and when (principle 1, §11 Audit).</summary>
public sealed record DivergenceStamp(Decider Decider, DateTimeOffset DecidedAt);
