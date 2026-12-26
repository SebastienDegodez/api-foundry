using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Shared;

/// <summary>
/// The APIs that stop the archiving of a team space (A2.2). In <c>Shared</c>, as <see cref="IPartnerAccess"/>, and served by the Catalogue,
/// for the same reason.
/// </summary>
public interface IApisToTransfer
{
    /// <summary>
    /// What the catalogue holds now, which tells the APIs of any space to an administrator of these teams; none before the first pass, and
    /// never one deleted. Fails when the repositories of the spaces cannot be read: a space is not archived on a doubt.
    /// </summary>
    Task<SpaceHoldings> ReadAsync(IReadOnlyCollection<TeamSpaceId> teams, CancellationToken cancellationToken);
}

/// <summary>
/// The APIs of this space, the assignments being these. It reads nothing itself: it is asked under the lock of the journal of the
/// assignments, from what is held at that very moment.
/// </summary>
public delegate ApisToTransfer SpaceHoldings(TeamSpaceId space, AssignedApis assigned);
