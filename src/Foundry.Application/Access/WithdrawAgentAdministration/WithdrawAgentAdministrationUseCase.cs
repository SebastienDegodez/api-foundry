using Foundry.Application.Shared;
using Foundry.Domain.Access;

namespace Foundry.Application.Access;

/// <summary>
/// Handles <see cref="WithdrawAgentAdministrationCommand"/> (A6.8): for the person of the agent alone, signed in to the web page, whatever became of their own rights. It
/// counts from the next call of the agent on.
/// </summary>
public sealed class WithdrawAgentAdministrationUseCase(IAgentConnectionJournalGateway journal, IPersonSignedIn signedIn, TimeProvider clock, IUserAuthorization authorization)
{
    public async Task HandleAsync(WithdrawAgentAdministrationCommand command, CancellationToken cancellationToken)
    {
        authorization.RequireInternalUser();
        var (id, named) = command;
        var (person, standing) = (signedIn.Read() ?? throw new WebSignInRequiredException()).Person;
        var agent = named.For(person) ?? throw new AgentNotFoundException();
        using WriteBudget budget = WriteBudget.After(WriteBudget.StoreWrite, cancellationToken);
        await journal.RecordAsync(id, agents => agents.AdministerNothing(agent, new RoleTrace(standing.Login, clock.GetUtcNow())), budget.Token);
    }
}
