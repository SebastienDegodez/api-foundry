using Foundry.Application.Shared;
using Foundry.Domain.Access;

namespace Foundry.Application.Access;

/// <summary>Handles <see cref="RefuseAgentCommand"/> (A6.5): the agent has no right, and waits again only once it asks again.</summary>
public sealed class RefuseAgentUseCase(IAgentConnectionJournalGateway journal, IPersonSignedIn signedIn, TimeProvider clock, IUserAuthorization authorization)
{
    public async Task HandleAsync(RefuseAgentCommand command, CancellationToken cancellationToken)
    {
        authorization.RequireInternalUser();
        var (id, client) = command;
        var (person, standing) = (signedIn.Read() ?? throw new WebSignInRequiredException()).Person;
        using WriteBudget budget = WriteBudget.After(WriteBudget.StoreWrite, cancellationToken);
        await journal.RecordAsync(id, agents => agents.Answer(new PersonAgent(person, client), AgentAnswer.Refusal, new RoleTrace(standing.Login, clock.GetUtcNow())), budget.Token);
    }
}
