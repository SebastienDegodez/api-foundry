using Foundry.Domain.Access;

namespace Foundry.Application.Access;

/// <summary>Query: what the agent of this call may do, the call being made with the identity of this person (A6.5).</summary>
public sealed record IdentifyAgentQuery(PersonId Person, AgentReference Agent);
