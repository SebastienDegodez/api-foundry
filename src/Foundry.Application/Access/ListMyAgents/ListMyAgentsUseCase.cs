using Foundry.Application.Shared;

namespace Foundry.Application.Access;

/// <summary>Lists the agents the person signed in to the web page connected (A6.10), whatever became of their roles, never somebody else's.</summary>
public sealed class ListMyAgentsUseCase(IKeptAgentConnectionsGateway kept, IAgentUsesGateway uses, IPersonSignedIn signedIn, TimeProvider clock)
{
    public async Task<ConnectedAgentsViewModel> HandleAsync(CancellationToken cancellationToken)
    {
        var person = (signedIn.Read() ?? throw new WebSignInRequiredException()).Person.Id;
        return await ConnectedAgents.ToldAsync((await kept.ReadAsync(cancellationToken)).ConnectedFor(person), uses, clock.GetUtcNow(), cancellationToken);
    }
}
