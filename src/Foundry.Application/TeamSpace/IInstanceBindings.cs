using Foundry.Domain.TeamContext;

namespace Foundry.Application.TeamSpace;

/// <summary>Port: every binding of repositories to team spaces on the instance, whether its settings write it or an administrator decided it (A2.8), read again on every call.</summary>
public interface IInstanceBindings
{
    ValueTask<RepositoryOwners> OwnersAsync(CancellationToken cancellationToken);
}
