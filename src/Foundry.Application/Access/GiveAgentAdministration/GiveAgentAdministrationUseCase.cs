using Foundry.Application.Shared;
using Foundry.Domain.Access;

namespace Foundry.Application.Access;

/// <summary>
/// Handles <see cref="GiveAgentAdministrationCommand"/> (A6.8): for the person of the agent alone, signed in to the web page, on what they administer themselves
/// in the team space of the agent, for <see cref="AgentAdministration.MostDays"/> days at most. It is bounded again by their rights at each call of the agent.
/// </summary>
public sealed class GiveAgentAdministrationUseCase(
    IAgentConnectionJournalGateway journal, ISpaceApis apis, IPersonSignedIn signedIn, TimeProvider clock, IUserAuthorization authorization)
{
    public async Task HandleAsync(GiveAgentAdministrationCommand command, CancellationToken cancellationToken)
    {
        var (id, named, (charge, days)) = command;
        var (person, standing) = (signedIn.Read() ?? throw new WebSignInRequiredException()).Person;
        var agent = named.For(person) ?? throw new AgentNotFoundException();
        var space = (await journal.ReadAsync(cancellationToken)).RightsOf(agent)?.Scope.Space ?? throw new AgentNotFoundException();
        authorization.RequireTeamMember(space);
        await AgentGiving.RequireMayAdministerAsync(apis, authorization, space, charge, cancellationToken);
        RoleTrace trace = new(standing.Login, clock.GetUtcNow());
        var given = AgentAdministration.From(trace.At, charge, days);
        using WriteBudget budget = WriteBudget.After(WriteBudget.StoreWrite, cancellationToken);
        await journal.RecordAsync(id, agents => agents.Administer(agent, space, given, trace), budget.Token);
    }
}
