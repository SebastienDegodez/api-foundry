using Foundry.Application.TeamSpace;
using Foundry.Application.Shared.TeamContext;
using Foundry.Domain.SharedKernel;

namespace Foundry.UnitTest.AiGapFilling;

/// <summary>
/// The AI each team space chose, in memory (internal gateway, in-memory by policy); the key <c>ai</c> of
/// <c>config.yaml</c> is proven by the team folder tests.
/// </summary>
internal sealed class InMemoryTeamAiChoices : ITeamAiChoicesGateway
{
    private readonly Dictionary<TeamSpaceId, AiProvider> choices = [];

    /// <summary>The team space names this provider under the key ai of its config.yaml.</summary>
    public void Choose(TeamSpaceId teamSpaceId, AiProvider provider) => choices[teamSpaceId] = provider;

    public ValueTask<AiProvider?> AiProviderOfAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
        ValueTask.FromResult(AiProviderOf(teamSpaceId));

    public AiProvider? AiProviderOf(TeamSpaceId teamSpaceId) => choices.GetValueOrDefault(teamSpaceId);
}
