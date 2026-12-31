using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Access;

/// <summary>
/// Port: the team spaces no administrator created, since a space is also known by a role given there (which no longer gives birth to one), a repository bound to it,
/// its folder or anything Foundry keeps under its identifier (A2.2). The identity provider does not list its groups: a space whose group left
/// nothing in Foundry yet is not told.
/// </summary>
public interface IExistingSpaces
{
    /// <summary>These spaces; one may be told more than once. Fails when one source cannot be read: an identifier must not be taken for a free one.</summary>
    Task<IReadOnlyCollection<TeamSpaceId>> ReadAsync(CancellationToken cancellationToken);

    /// <summary>Those of the sources that can be read, to choose a space in a list: one missing says nothing of its identifier.</summary>
    Task<IReadOnlyCollection<TeamSpaceId>> ReadableAsync(CancellationToken cancellationToken);

    /// <summary>The identifiers no space may ever have: the group of the administrators of the instance.</summary>
    IReadOnlyCollection<TeamSpaceId> Reserved();
}
