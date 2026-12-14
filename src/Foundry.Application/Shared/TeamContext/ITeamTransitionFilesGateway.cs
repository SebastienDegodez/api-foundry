using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Shared.TeamContext;

/// <summary>
/// Gateway: « Which transitions does this team space declare between the states of its resources? » (E3.5, §14) The
/// entries of its <c>.foundry/dictionaries/transitions.yaml</c>, in file order; none when the file is missing, too large,
/// not a regular file, outside the team space's folder or unreadable.
/// </summary>
public interface ITeamTransitionFilesGateway
{
    IReadOnlyList<DeclaredTransition> Transitions(TeamSpaceId teamSpaceId);

    /// <summary>The async twin of <see cref="Transitions"/>: the same entries, read without blocking.</summary>
    ValueTask<IReadOnlyList<DeclaredTransition>> TransitionsAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken);

    /// <summary>One entry as written: the state field, the state before and after.</summary>
    sealed record DeclaredTransition(string? Field, string? From, string? To);
}
