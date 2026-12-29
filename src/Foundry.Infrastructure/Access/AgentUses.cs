using Foundry.Application.Access;
using Foundry.Domain.Access;

namespace Foundry.Infrastructure.Access;

/// <summary>
/// The last activity of the agents (A6.10), kept as the last use of a personal token is: once an hour whatever the replicas, and told as unknown when it cannot
/// be read (<see cref="AgentFingerprint"/>).
/// </summary>
internal sealed class AgentUses(RememberedTokenUses uses) : IAgentUsesGateway
{
    public Task KeepAsync(AgentUse use, CancellationToken cancellationToken) => uses.KeepAsync(new TokenUse(AgentFingerprint.Of(use.Agent), use.At), cancellationToken);

    public async Task<IReadOnlyDictionary<PersonAgent, DateTimeOffset?>> LastOfAsync(IReadOnlyCollection<PersonAgent> agents, CancellationToken cancellationToken)
    {
        var asked = agents.ToDictionary(AgentFingerprint.Of);
        return (await uses.LastOfAsync(asked.Keys, cancellationToken).ConfigureAwait(false)).ToDictionary(use => asked[use.Key], use => use.Value);
    }
}
