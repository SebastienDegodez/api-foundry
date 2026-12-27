using Foundry.Application.Shared;
using Foundry.Domain.Access;

namespace Foundry.Application.Access;

/// <summary>Port: the archiving of the team spaces, as the administrators decided it (A2.2), only read.</summary>
public interface IKeptSpaceArchivesGateway
{
    /// <summary>Every decision; fails with <see cref="ArchivedSpacesUnreadableException"/> when one cannot be read, since skipping it could open a space.</summary>
    Task<SpaceArchives> ReadAsync(CancellationToken cancellationToken);
}
