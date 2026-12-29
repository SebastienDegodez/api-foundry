using Foundry.Domain.Access;

namespace Foundry.Application.Access;

/// <summary>
/// Port: the last activity of each agent (A6.10), told within <see cref="TokenUse.Precision"/>. It is no part of what the agent may do: one lost
/// changes no right.
/// </summary>
public interface IAgentUsesGateway
{
    /// <summary>Keeps this use, unless the one kept, by any replica, is recent enough.</summary>
    Task KeepAsync(AgentUse use, CancellationToken cancellationToken);

    /// <summary>The last use kept of these agents: one of which none was kept is left out, one whose use cannot be read has no instant. It never fails for a use.</summary>
    Task<IReadOnlyDictionary<PersonAgent, DateTimeOffset?>> LastOfAsync(IReadOnlyCollection<PersonAgent> agents, CancellationToken cancellationToken);
}
