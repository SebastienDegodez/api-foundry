using Foundry.Application.Shared;
using Foundry.Domain.Access;

namespace Foundry.Application.Access;

/// <summary>
/// Handles <see cref="ReadAgentHistoryQuery"/> (A6.11): for the person of the agent or an administrator of the instance, signed in to the web page, even once it is
/// disconnected; anyone else reads <see cref="AgentNotFoundException"/>, as for an agent that never was.
/// </summary>
public sealed class ReadAgentHistoryUseCase(
    IKeptAgentConnectionsGateway kept, IKeptAgentHistoryGateway history, IPersonSignedIn signedIn, TimeProvider clock, IUserAuthorization authorization)
{
    public async Task<AgentHistoryViewModel> HandleAsync(ReadAgentHistoryQuery query, CancellationToken cancellationToken)
    {
        var person = (signedIn.Read() ?? throw new WebSignInRequiredException()).Person.Id;
        var agent = (await kept.ReadAsync(cancellationToken)).Named(query.Agent);
        if (agent is null || (agent.Person != person && !authorization.AdministersTheInstance()))
        {
            throw new AgentNotFoundException();
        }

        var (entries, total) = await history.ReadAsync(agent, clock.GetUtcNow(), query.Rows, cancellationToken);
        return new AgentHistoryViewModel([.. entries.Select(Told)], total);
    }

    private static AgentCallViewModel Told(AgentHistoryEntry entry)
    {
        var (((operation, target), (right, outcome)), at) = entry;
        return new(at, operation, target, right is { } used ? PersonalTokenPermissions.TextOf(used) : null, AgentOutcomes.TextOf(outcome));
    }
}
