using Foundry.Application.TeamSpace.Published;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;

namespace Foundry.Application.TeamSpace;

/// <summary>
/// Port of <see cref="DeclareSubscriptionUseCase"/>, <see cref="WithdrawSubscriptionUseCase"/> and
/// <see cref="TeamSpaceSubscriptions"/> (FR-303): the subscriptions each team space declares in its
/// <c>.foundry/subscriptions.yaml</c>.
/// </summary>
public interface ITeamSubscriptionFilesGateway
{
    /// <summary>Changes the subscriptions of this team space, one change at a time: reads them, applies the change, writes them.</summary>
    ValueTask ChangeAsync(TeamSpaceId teamSpace, Func<TeamSubscriptions, TeamSubscriptions> change, CancellationToken cancellationToken);

    /// <summary>The subscriptions of every team space, as written; none for a team space without the file.</summary>
    ValueTask<IReadOnlyList<DeclaredSubscription>> DeclaredAsync(CancellationToken cancellationToken);
}
