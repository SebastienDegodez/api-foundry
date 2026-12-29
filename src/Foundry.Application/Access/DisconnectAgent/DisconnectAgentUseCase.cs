using Foundry.Application.Shared;
using Foundry.Domain.Access;

namespace Foundry.Application.Access;

/// <summary>
/// Handles <see cref="DisconnectAgentCommand"/> (A6.10): for the person of the agent, whatever became of their roles, or an administrator of the instance, signed
/// in to the web page; anyone else reads <see cref="AgentNotFoundException"/>, as for an agent that never was. The agent does nothing from its next call on.
/// </summary>
public sealed class DisconnectAgentUseCase(IAgentConnectionJournalGateway journal, IPersonSignedIn signedIn, TimeProvider clock, IUserAuthorization authorization)
{
    public async Task HandleAsync(DisconnectAgentCommand command, CancellationToken cancellationToken)
    {
        var (id, named) = command;
        var (person, standing) = (signedIn.Read() ?? throw new WebSignInRequiredException()).Person;
        var agent = named.For(person) ?? await OfSomebodyElseAsync(named, cancellationToken);
        using WriteBudget budget = WriteBudget.After(WriteBudget.StoreWrite, cancellationToken);
        await journal.RecordAsync(id, agents => agents.Disconnect(agent, new RoleTrace(standing.Login, clock.GetUtcNow())), budget.Token);
    }

    private async Task<PersonAgent> OfSomebodyElseAsync(AgentReference named, CancellationToken cancellationToken)
    {
        if (!authorization.AdministersTheInstance())
        {
            throw new AgentNotFoundException();
        }

        return (await journal.ReadAsync(cancellationToken)).Connected().Select(entry => entry.Agent).FirstOrDefault(agent => AgentReference.Of(agent) == named)
            ?? throw new AgentNotFoundException();
    }
}
