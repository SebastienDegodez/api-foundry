using Foundry.Domain.SharedKernel;

namespace Foundry.Application.TeamSpace.Published;

/// <summary>
/// Query published by Team context: the team spaces the settings of the instance bind to a repository, those that
/// have a folder and those an API is assigned to, which Access lists to an administrator and never lets be created again (A2.2). Implemented by
/// DeclaredTeamSpaces of Team context.
/// </summary>
public interface IDeclaredTeamSpaces
{
    /// <summary>These team spaces, each once.</summary>
    ValueTask<IReadOnlyList<TeamSpaceId>> DeclaredAsync(CancellationToken cancellationToken);
}
