using Foundry.Application.TeamSpace.Published;

namespace Foundry.Application.TeamSpace;

/// <summary>
/// The implementation of <see cref="ITeamSpaceSubscriptions"/> (FR-303): the subscriptions every team space declares, read
/// again on every call from their folders. No entry point: the catalogue calls it through the interface.
/// </summary>
public sealed class TeamSpaceSubscriptions(ITeamSubscriptionFilesGateway files) : ITeamSpaceSubscriptions
{
    public ValueTask<IReadOnlyList<DeclaredSubscription>> DeclaredAsync(CancellationToken cancellationToken) => files.DeclaredAsync(cancellationToken);
}
