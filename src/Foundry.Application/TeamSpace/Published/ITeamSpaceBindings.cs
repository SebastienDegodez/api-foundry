using Foundry.Domain.SharedKernel;

namespace Foundry.Application.TeamSpace.Published;

/// <summary>
/// Published query interface of Team context's repository bindings (E1.1, §11 Isolation): whether an administrator bound a
/// repository to a team space, so that the team space may read it.
/// Implemented by TeamSpaceBindings of Team context.
/// </summary>
public interface ITeamSpaceBindings
{
    /// <summary>Whether a binding of the team space covers the repository: a team space bound to nothing covers none.</summary>
    ValueTask<bool> CoversAsync(TeamSpaceId teamSpaceId, RepositoryName repository, CancellationToken cancellationToken);
}
