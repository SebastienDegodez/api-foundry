namespace Foundry.Domain.Access;

/// <summary>
/// What an agent asked of Foundry (A6.11): the operation, as the contract of Foundry writes it (<c>GET /api/portal/apis/{name}/context.md</c>), and what
/// it is about, an API for instance; none when the address names nothing. Never what the call or its answer held.
/// </summary>
public sealed record AgentAction(string Operation, string? Target);
