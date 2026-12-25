using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Access;

/// <summary>
/// Port: the team spaces no administrator created, since a space is also born from a role given there, a repository bound to it,
/// its folder or the work of a group of its name (A2.2). The identity provider does not list its groups: a space whose group left
/// nothing in Foundry yet is not told.
/// </summary>
public interface IExistingSpaces
{
    /// <summary>These spaces; one may be told more than once.</summary>
    Task<IReadOnlyCollection<TeamSpaceId>> ReadAsync(CancellationToken cancellationToken);

    /// <summary>The identifiers no space may ever have: the group of the administrators of the instance.</summary>
    IReadOnlyCollection<TeamSpaceId> Reserved();
}
