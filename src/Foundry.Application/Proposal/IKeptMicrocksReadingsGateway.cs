using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Proposal;

/// <summary>Port: the last reading of Microcks of each team space, as it is read (EP-001-S12). Reads only.</summary>
public interface IKeptMicrocksReadingsGateway
{
    /// <summary>The last reading kept for the team space, read without blocking; none when nothing was kept.</summary>
    ValueTask<MicrocksReading?> ReadAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken);
}
