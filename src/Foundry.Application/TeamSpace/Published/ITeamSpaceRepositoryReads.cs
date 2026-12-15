using Foundry.Domain.SharedKernel;

namespace Foundry.Application.TeamSpace.Published;

/// <summary>
/// Published query interface of Team context's repository reach (§11 Isolation, E1.1): the repositories a team space's
/// settings name and the scopes an administrator bound to it, as plain records. The reach rule is decided by the caller.
/// Synchronous for the bindings while the downstream ports are. Implemented by TeamSpaceRepositoryReads of Team context.
/// </summary>
public interface ITeamSpaceRepositoryReads
{
    /// <summary>The repositories the settings name, in the order they name them, read without blocking.</summary>
    ValueTask<IReadOnlyList<RepositoryName>> NamedRepositoriesOfAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken);

    /// <summary>The scopes an administrator bound to the team space; none when it bound nothing.</summary>
    IReadOnlyList<PublishedRepositoryScope> BoundScopesOf(TeamSpaceId teamSpaceId);
}
