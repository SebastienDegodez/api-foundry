using Foundry.Domain.Access;

namespace Foundry.Application.Access;

/// <summary>
/// Port: the calls of the agents (A6.11), within the limits of <see cref="AgentHistory"/>. It is no part of what an agent may do: one lost changes no right.
/// </summary>
public interface IAgentHistoryGateway : IKeptAgentHistoryGateway
{
    /// <summary>Keeps this call, unless too many of its day are.</summary>
    Task KeepAsync(PersonAgent agent, AgentHistoryEntry entry, CancellationToken cancellationToken);

    /// <summary>Forgets the calls of every agent that are no longer kept at this instant.</summary>
    Task ForgetAsync(DateTimeOffset now, CancellationToken cancellationToken);
}
