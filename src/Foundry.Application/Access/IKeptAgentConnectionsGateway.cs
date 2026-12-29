using Foundry.Domain.Access;

namespace Foundry.Application.Access;

/// <summary>Port: the agents and what they may do, as they stand now, read again at each call (A6.5).</summary>
public interface IKeptAgentConnectionsGateway
{
    Task<AgentConnections> ReadAsync(CancellationToken cancellationToken);
}
