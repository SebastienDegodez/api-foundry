using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Shared.TeamContext;

/// <summary>
/// Handles <see cref="RetrieveTeamTransitionsQuery"/> from the team space's own <c>.foundry/dictionaries/transitions.yaml</c>,
/// read again on every call (E3.5, §14): at most <see cref="MostTransitions"/> entries, each a field, a from and a to state
/// of at most <see cref="LongestText"/> characters; an entry missing one of them, over these bounds, or whose from and to
/// states are the same, is skipped alone.
/// </summary>
public sealed class RetrieveTeamTransitionsUseCase(ITeamTransitionFilesGateway files)
{
    internal const int MostTransitions = 200;
    internal const int LongestText = 100;

    public TeamTransitions Retrieve(RetrieveTeamTransitionsQuery query) =>
        new(files.Transitions(query.TeamSpaceId).Where(Readable).Take(MostTransitions).Select(View).ToValueList());

    private static bool Readable(ITeamTransitionFilesGateway.DeclaredTransition transition) =>
        new[] { transition.Field, transition.From, transition.To }.All(Written)
        && transition.From!.Trim() != transition.To!.Trim();

    private static bool Written(string? text) => text is not null && !string.IsNullOrWhiteSpace(text) && text.Length <= LongestText;

    private static TeamTransitions.TeamTransitionView View(ITeamTransitionFilesGateway.DeclaredTransition transition) =>
        new(transition.Field!.Trim(), transition.From!.Trim(), transition.To!.Trim());
}
