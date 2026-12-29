using Foundry.Domain.Access;

namespace Foundry.Application.Access;

/// <summary>Port: the journal of the agents (A6.5, principle 7), appended, never rewritten.</summary>
public interface IAgentConnectionJournalGateway : IKeptAgentConnectionsGateway
{
    /// <summary>
    /// Records, under this identifier, what <paramref name="decide"/> decides from the agents as they stand at that very moment; nothing when it
    /// decides nothing or refuses.
    /// </summary>
    Task RecordAsync(RoleDecisionId id, Func<AgentConnections, AgentEntry?> decide, CancellationToken cancellationToken);
}
