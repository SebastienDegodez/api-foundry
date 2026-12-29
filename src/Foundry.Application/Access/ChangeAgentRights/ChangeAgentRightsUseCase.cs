using Foundry.Application.Shared;
using Foundry.Domain.Access;

namespace Foundry.Application.Access;

/// <summary>
/// Handles <see cref="ChangeAgentRightsCommand"/> (A6.10): for the person of the agent alone, signed in to the web page; nobody else gives their rights
/// to their agent, and no agent changes its own. To give asks for the right to change something in the team space; to take back asks nothing. It counts
/// from the next call of the agent on.
/// </summary>
public sealed class ChangeAgentRightsUseCase(IAgentConnectionJournalGateway journal, IPersonSignedIn signedIn, TimeProvider clock, IUserAuthorization authorization)
{
    public async Task HandleAsync(ChangeAgentRightsCommand command, CancellationToken cancellationToken)
    {
        var (id, named, mayPropose) = command;
        var (person, standing) = (signedIn.Read() ?? throw new WebSignInRequiredException()).Person;
        var agent = named.For(person) ?? throw new AgentNotFoundException();
        var space = (await journal.ReadAsync(cancellationToken)).RightsOf(agent)?.Scope.Space ?? throw new AgentNotFoundException();
        if (mayPropose)
        {
            authorization.RequireTeamMember(space);
            AgentGiving.RequireMayPropose(authorization, space);
        }

        var given = new TokenScope(space, mayPropose ? TokenAbility.Generation : TokenAbility.Reading);
        using WriteBudget budget = WriteBudget.After(WriteBudget.StoreWrite, cancellationToken);
        await journal.RecordAsync(id, agents => agents.Change(agent, given, new RoleTrace(standing.Login, clock.GetUtcNow())), budget.Token);
    }
}
