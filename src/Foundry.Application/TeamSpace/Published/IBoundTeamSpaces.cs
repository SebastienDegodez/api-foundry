using Foundry.Domain.SharedKernel;

namespace Foundry.Application.TeamSpace.Published;

/// <summary>
/// Published query interface of Team context's repository bindings: the team spaces the settings of the instance name, which
/// Access offers an administrator to give roles in (A2.2). Implemented by BoundTeamSpaces of Team context.
/// </summary>
public interface IBoundTeamSpaces
{
    /// <summary>The team spaces an administrator bound to a repository, each once.</summary>
    IReadOnlyList<TeamSpaceId> Bound();
}
