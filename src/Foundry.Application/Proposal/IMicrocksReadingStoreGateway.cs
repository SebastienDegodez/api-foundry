using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Proposal;

/// <summary>
/// Port: where the projection keeps the last reading of Microcks of each team space (FR-104, NFR-03), and where the team
/// space reads it; a page never reads Microcks. A team space reads only its own (§11 Isolation).
/// </summary>
public interface IMicrocksReadingStoreGateway
{
    /// <summary>Replaces the team space's reading with this one.</summary>
    void Write(TeamSpaceId teamSpaceId, MicrocksReading reading);

    /// <summary>The async twin of <see cref="Write"/>: the same replacement, done without blocking.</summary>
    ValueTask WriteAsync(TeamSpaceId teamSpaceId, MicrocksReading reading, CancellationToken cancellationToken);

    /// <summary>The team space's last reading; none before the first one.</summary>
    MicrocksReading? Read(TeamSpaceId teamSpaceId);

    /// <summary>The async twin of <see cref="Read"/>: the same reading, read without blocking.</summary>
    ValueTask<MicrocksReading?> ReadAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken);
}
