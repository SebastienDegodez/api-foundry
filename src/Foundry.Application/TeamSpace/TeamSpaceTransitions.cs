using Foundry.Application.Shared.TeamContext;
using Foundry.Application.TeamSpace.Published;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.TeamSpace;

/// <summary>
/// The implementation of <see cref="ITeamSpaceTransitions"/>: the transitions a team space declares, read again on every call
/// from its <c>.foundry/dictionaries/transitions.yaml</c> (E3.5, §14): at most <see cref="MostTransitions"/> entries, each a
/// field, a from and a to state of at most <see cref="LongestText"/> characters; an entry missing one of them, over these
/// bounds, or whose from and to states are the same, is skipped alone. No entry point: the downstream adapter of Design calls
/// it through the interface.
/// </summary>
public sealed class TeamSpaceTransitions(ITeamTransitionFilesGateway files) : ITeamSpaceTransitions
{
    internal const int MostTransitions = 200;
    internal const int LongestText = 100;

    public TeamTransitions Transitions(TeamSpaceId teamSpaceId) => Published(files.Transitions(teamSpaceId));

    public async ValueTask<TeamTransitions> TransitionsAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
        Published(await files.TransitionsAsync(teamSpaceId, cancellationToken));

    private static TeamTransitions Published(IReadOnlyList<ITeamTransitionFilesGateway.DeclaredTransition> declared) =>
        new(declared.Where(Readable).Take(MostTransitions).Select(View).ToValueList());

    private static bool Readable(ITeamTransitionFilesGateway.DeclaredTransition transition) =>
        new[] { transition.Field, transition.From, transition.To }.All(Written)
        && transition.From!.Trim() != transition.To!.Trim();

    private static bool Written(string? text) => !string.IsNullOrWhiteSpace(text) && text.Length <= LongestText;

    private static TeamTransitions.TeamTransitionView View(ITeamTransitionFilesGateway.DeclaredTransition transition) =>
        new(transition.Field!.Trim(), transition.From!.Trim(), transition.To!.Trim());
}
