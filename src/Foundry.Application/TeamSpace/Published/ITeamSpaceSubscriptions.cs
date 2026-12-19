namespace Foundry.Application.TeamSpace.Published;

/// <summary>
/// Published query interface of Team context's declared subscriptions (FR-303, §11 Isolation): the APIs and operations
/// every team space subscribes to, dated, so that a team the traffic does not show is still a consumer. Implemented by
/// TeamSpaceSubscriptions of Team context.
/// </summary>
public interface ITeamSpaceSubscriptions
{
    /// <summary>Every subscription declared by a team space, read without blocking; none when no team space declares one.</summary>
    ValueTask<IReadOnlyList<DeclaredSubscription>> DeclaredAsync(CancellationToken cancellationToken);
}
