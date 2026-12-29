using Foundry.Domain.Access;

namespace Foundry.Application.Access;

/// <summary>Tells the agents connected as the pages show them (A6.10), each with its last activity. Takes its port as an argument.</summary>
internal static class ConnectedAgents
{
    internal static async Task<ConnectedAgentsViewModel> ToldAsync(IReadOnlyList<AgentEntry> connected, IAgentUsesGateway uses, DateTimeOffset now, CancellationToken cancellationToken)
    {
        var last = await uses.LastOfAsync([.. connected.Select(entry => entry.Agent)], cancellationToken);
        return new ConnectedAgentsViewModel([.. connected.Select(entry => Told(entry, last, now))]);
    }

    private static ConnectedAgentViewModel Told(AgentEntry entry, IReadOnlyDictionary<PersonAgent, DateTimeOffset?> last, DateTimeOffset now)
    {
        var (agent, (answer, (person, givenAt))) = entry;
        var ((space, permission), administration) = answer.Rights!.At(now);
        var kept = last.TryGetValue(agent, out var used);
        return new(AgentReference.Of(agent).Text, agent.Client.Id, person, new AgentRightsViewModel(space.Value, permission >= TokenAbility.Generation, givenAt)
        {
            Administration = administration is var (charge, lastDay) ? new(charge.Api?.Value, lastDay) : null,
        }, used, kept && used is null);
    }
}
