using Foundry.Domain.TeamContext;

namespace Foundry.Application.TeamSpace;

/// <summary>
/// Port: what the team spaces of the instance hold: every binding of a repository to one, whether the settings write it or an
/// administrator decided it (A2.8), and every API an administrator assigned to one (A4.1). Read again on every call, both together: when
/// either cannot be read, it fails and nobody is told anything.
/// </summary>
public interface IInstanceBindings
{
    ValueTask<RepositoryOwners> OwnersAsync(CancellationToken cancellationToken);
}
