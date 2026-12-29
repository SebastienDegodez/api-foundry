using Foundry.Application.Shared;
using Foundry.Domain.Access;

namespace Foundry.Application.Access;

/// <summary>
/// Handles <see cref="IdentifyAgentQuery"/> (A6.5): what the person ticked for this agent, read again at every call. It decides no right:
/// <see cref="IUserAuthorization"/> does, within it. An agent that is not connected, or that comes with the identity of another person than its own,
/// is refused with <see cref="AgentNotConnectedException"/>.
/// </summary>
public sealed class IdentifyAgentUseCase(IKeptAgentConnectionsGateway kept)
{
    public async Task<TokenScope> HandleAsync(IdentifyAgentQuery query, CancellationToken cancellationToken)
    {
        var agent = query.Agent.For(query.Person) ?? throw new AgentNotConnectedException();
        return (await kept.ReadAsync(cancellationToken)).ScopeOf(agent) ?? throw new AgentNotConnectedException();
    }
}
