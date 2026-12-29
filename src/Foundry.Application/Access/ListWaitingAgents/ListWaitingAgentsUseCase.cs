using Foundry.Application.Shared;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Access;

/// <summary>Reads the page « Connecter un agent » (A6.5) for the person signed in to the web page: their own agents, never somebody else's.</summary>
public sealed class ListWaitingAgentsUseCase(
    IKeptAgentConnectionsGateway kept, ISpaceApis apis, IPersonSignedIn signedIn, TimeProvider clock, IUserAuthorization authorization)
{
    public async Task<WaitingAgentsViewModel> HandleAsync(CancellationToken cancellationToken)
    {
        var person = (signedIn.Read() ?? throw new WebSignInRequiredException()).Person.Id;
        var agents = await kept.ReadAsync(cancellationToken);
        List<AgentSpaceViewModel> spaces = [];
        foreach (var space in authorization.TeamSpaces().OrderBy(space => space.Value, StringComparer.Ordinal))
        {
            spaces.Add(await SpaceOfAsync(space, cancellationToken));
        }

        return new WaitingAgentsViewModel(
            agents.WaitingFor(person, clock.GetUtcNow()).Select(entry => new WaitingAgentViewModel(entry.Agent.Client.Id, entry.Moment.Trace.At)).ToValueList(),
            spaces.ToValueList(),
            agents.AreConnectedFor(person));
    }

    private async Task<AgentSpaceViewModel> SpaceOfAsync(TeamSpaceId space, CancellationToken cancellationToken) => new(
        space.Value, AgentGiving.MayPropose(authorization, space), AgentGiving.ManagesRoles(authorization, space),
        (await AgentGiving.ManagedApisAsync(apis, authorization, space, cancellationToken)).Select(api => api.Value).ToValueList());
}
