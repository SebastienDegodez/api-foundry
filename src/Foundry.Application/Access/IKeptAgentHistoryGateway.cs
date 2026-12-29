using Foundry.Domain.Access;

namespace Foundry.Application.Access;

/// <summary>Port: what is kept of the calls of the agents, for who only reads it (A6.11).</summary>
public interface IKeptAgentHistoryGateway
{
    /// <summary>These rows of the calls of this agent still kept at this instant, the last first, and how many there are.</summary>
    /// <exception cref="AgentHistoryUnreadableException">They cannot be read.</exception>
    Task<AgentHistoryRead> ReadAsync(PersonAgent agent, DateTimeOffset now, AgentHistoryRows rows, CancellationToken cancellationToken);
}

/// <summary>The rows asked: how many come before the first one, and how many are read at most.</summary>
public sealed record AgentHistoryRows(int Before, int Most);

/// <summary>The rows read, and how many calls are kept in all.</summary>
public sealed record AgentHistoryRead(IReadOnlyList<AgentHistoryEntry> Entries, int Total);
