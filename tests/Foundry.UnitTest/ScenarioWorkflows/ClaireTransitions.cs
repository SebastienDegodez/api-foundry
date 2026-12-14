using Foundry.Application.Shared.TeamContext;
using Foundry.Domain.SharedKernel;

namespace Foundry.UnitTest.ScenarioWorkflows;

/// <summary>
/// The transitions of the <c>.foundry/dictionaries/transitions.yaml</c> of Claire's team (internal gateway, in-memory by
/// policy); another team space has none. The file-system reader is proven by the infrastructure tests.
/// </summary>
internal sealed class ClaireTransitions(TeamSpaceId teamSpaceId) : ITeamTransitionFilesGateway
{
    private readonly List<ITeamTransitionFilesGateway.DeclaredTransition> transitions = [];

    internal void Declare(string field, string from, string to) => transitions.Add(new ITeamTransitionFilesGateway.DeclaredTransition(field, from, to));

    public IReadOnlyList<ITeamTransitionFilesGateway.DeclaredTransition> Transitions(TeamSpaceId teamSpace) => teamSpaceId.Equals(teamSpace) ? [.. transitions] : [];

    public ValueTask<IReadOnlyList<ITeamTransitionFilesGateway.DeclaredTransition>> TransitionsAsync(TeamSpaceId teamSpace, CancellationToken cancellationToken) =>
        ValueTask.FromResult(Transitions(teamSpace));
}
