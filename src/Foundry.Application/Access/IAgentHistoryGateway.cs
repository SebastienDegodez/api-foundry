using Foundry.Domain.Access;

namespace Foundry.Application.Access;

/// <summary>
/// Port: the calls of the agents (A6.11), within the limits of <see cref="AgentHistory"/>. It is no part of what an agent may do: one lost changes no right.
/// </summary>
public interface IAgentHistoryGateway
{
    /// <summary>Keeps this call, unless too many of its day are, and forgets those too old.</summary>
    Task KeepAsync(PersonAgent agent, AgentHistoryEntry entry, CancellationToken cancellationToken);

    /// <summary>These rows of the calls of this agent still kept at this instant, the last first, and how many there are.</summary>
    /// <exception cref="AgentHistoryUnreadableException">They cannot be read.</exception>
    Task<AgentHistoryRead> ReadAsync(PersonAgent agent, DateTimeOffset now, AgentHistoryRows rows, CancellationToken cancellationToken);
}

/// <summary>The rows asked: how many come before the first one, and how many are read at most.</summary>
public sealed record AgentHistoryRows(int Before, int Most);

/// <summary>The rows read, and how many calls are kept in all.</summary>
public sealed record AgentHistoryRead(IReadOnlyList<AgentHistoryEntry> Entries, int Total);
