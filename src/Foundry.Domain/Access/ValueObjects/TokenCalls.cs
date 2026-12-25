namespace Foundry.Domain.Access;

/// <summary>The calls of a personal token already accepted in the current minute of the clock (NFR-A04).</summary>
public sealed record TokenCalls(int Accepted);
