using Foundry.Application.Shared;

namespace Foundry.Application.Access;

/// <summary>Lists every agent connected to the instance and whose each is (A6.10), for its administrators alone, signed in to the web page.</summary>
public sealed class ListInstanceAgentsUseCase(
    IKeptAgentConnectionsGateway kept, IAgentUsesGateway uses, IPersonSignedIn signedIn, TimeProvider clock, IUserAuthorization authorization)
{
    public async Task<ConnectedAgentsViewModel> HandleAsync(CancellationToken cancellationToken)
    {
        authorization.RequireAdministrator();
        _ = signedIn.Read() ?? throw new WebSignInRequiredException();
        return await ConnectedAgents.ToldAsync((await kept.ReadAsync(cancellationToken)).Connected(), uses, clock.GetUtcNow(), cancellationToken);
    }
}
