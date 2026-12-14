using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Design;

/// <summary>Port: the journal of the AI calls of each team space, as the administrator reads it (§11 Audit, §11 Isolation).</summary>
public interface IKeptAiUsageGateway
{
    /// <summary>
    /// Gives the reader each call the team space's journal keeps since this time, oldest first, one at a time; false when
    /// the journal cannot be read whole.
    /// </summary>
    ValueTask<bool> ReadAsync(TeamSpaceId teamSpaceId, DateTimeOffset since, Action<AiCallEntry> reader, CancellationToken cancellationToken);

    /// <summary>The team spaces whose journal holds a call.</summary>
    ValueTask<IReadOnlyList<TeamSpaceId>> TeamSpacesAsync(CancellationToken cancellationToken);
}
