namespace Foundry.Domain.Design;

/// <summary>
/// How the calls of a journey are correlated (§14 H9): by a business header, and by the trace id when a call carries
/// none, if the team falls back to it.
/// </summary>
public sealed record CorrelationRule(CorrelationHeader Header, TraceFallback Fallback);
