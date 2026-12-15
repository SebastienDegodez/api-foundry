using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;

namespace Foundry.Application.TeamSpace;

/// <summary>
/// Port: the memory journal of each team space as it is read (E4.2, PRD H1): « What does this team space remember? » A
/// team space reads only its own (§11 Isolation). Reads only.
/// </summary>
public interface IKeptMemoryGateway
{
    /// <summary>The memory, read without blocking.</summary>
    ValueTask<TeamMemory> MemoryAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken);
}
