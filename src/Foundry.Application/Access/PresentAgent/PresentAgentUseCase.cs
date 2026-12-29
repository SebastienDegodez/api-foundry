using Foundry.Application.Shared;

namespace Foundry.Application.Access;

/// <summary>
/// Handles <see cref="PresentAgentCommand"/> (A6.5): an agent not connected waits for its person, who finds it on the page « Connecter un agent ».
/// It is asked at each call of the agent: nothing is written for one that is connected or already waits.
/// </summary>
public sealed class PresentAgentUseCase(IAgentConnectionJournalGateway journal, TimeProvider clock, IUserAuthorization authorization)
{
    public async Task HandleAsync(PresentAgentCommand command, CancellationToken cancellationToken)
    {
        authorization.RequireInternalUser();
        var (id, agent) = command;
        if ((await journal.ReadAsync(cancellationToken)).Present(agent, clock.GetUtcNow()) is null)
        {
            return;
        }

        using WriteBudget budget = WriteBudget.After(WriteBudget.StoreWrite, cancellationToken);
        await journal.RecordAsync(id, agents => agents.Present(agent, clock.GetUtcNow()), budget.Token);
    }
}
