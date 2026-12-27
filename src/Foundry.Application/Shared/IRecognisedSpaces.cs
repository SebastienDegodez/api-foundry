using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Shared;

/// <summary>
/// The team spaces an administrator vouched for (A2.2), whatever the session of anybody says: a group of the identity provider whose name has
/// the form of an identifier makes its members contributors of a space of that name, even when nobody ever wanted one. In <c>Shared</c>, as
/// <see cref="IKnownTeamSpaces"/>, and served by Access, for the same reason.
/// </summary>
public interface IRecognisedSpaces
{
    /// <summary>
    /// Those an administrator created, and those where a role was decided. Never those known only by their folder or by what is kept under them:
    /// the members of such a group can write both by themselves.
    /// </summary>
    Task<IReadOnlyCollection<TeamSpaceId>> ReadAsync(CancellationToken cancellationToken);
}
