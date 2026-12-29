using Foundry.Application.Shared;
using Foundry.Domain.Access;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Access;

/// <summary>
/// Handles <see cref="ConnectAgentCommand"/> (A6.5): for the person signed in to the web page, never the agent itself, in a team space where they have
/// a role, and never more than they may do there. What they give is bounded again by their rights at each call of the agent.
/// </summary>
public sealed class ConnectAgentUseCase(
    IAgentConnectionJournalGateway journal, ISpaceApis apis, IPersonSignedIn signedIn, TimeProvider clock, IUserAuthorization authorization)
{
    public async Task HandleAsync(ConnectAgentCommand command, CancellationToken cancellationToken)
    {
        var (id, client, space, mayPropose) = command;
        var (person, standing) = (signedIn.Read() ?? throw new WebSignInRequiredException()).Person;
        authorization.RequireTeamMember(space);
        if (mayPropose)
        {
            AgentGiving.RequireMayPropose(authorization, space);
        }

        AgentRights given = new(
            new TokenScope(space, mayPropose ? TokenAbility.Generation : TokenAbility.Reading), await AdministrationAsync(space, command.Administration, cancellationToken));
        using WriteBudget budget = WriteBudget.After(WriteBudget.StoreWrite, cancellationToken);
        await journal.RecordAsync(id, agents => agents.Answer(new PersonAgent(person, client), AgentAnswer.Connection(given), new RoleTrace(standing.Login, clock.GetUtcNow())), budget.Token);
    }

    private async Task<AgentAdministration?> AdministrationAsync(TeamSpaceId space, AdministrationGiven? asked, CancellationToken cancellationToken)
    {
        if (asked is not { } given)
        {
            return null;
        }

        await AgentGiving.RequireMayAdministerAsync(apis, authorization, space, given.Charge, cancellationToken);
        return AgentAdministration.From(clock.GetUtcNow(), given.Charge, given.Days);
    }
}
