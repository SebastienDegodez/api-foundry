using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Design;

/// <summary>
/// Port: the journal of the AI calls, one per team space (§11 Audit, §11 Isolation): every call is kept with its input,
/// skill, score and model version.
/// </summary>
public interface IAiUsageJournalGateway
{
    /// <summary>
    /// Keeps this call in the team space's journal; false when it cannot be kept, and the call's answer is then not used
    /// (no AI call without its trace).
    /// </summary>
    bool Record(TeamSpaceId teamSpaceId, AiCalled call);

    /// <summary>
    /// Gives the reader each call the team space's journal keeps since this time, oldest first, one at a time; false when
    /// the journal cannot be read whole.
    /// </summary>
    bool Read(TeamSpaceId teamSpaceId, DateTimeOffset since, Action<AiCallEntry> reader);

    /// <summary>The team spaces whose journal holds a call.</summary>
    IReadOnlyList<TeamSpaceId> TeamSpaces();

    /// <summary>The async twin of <see cref="Record"/>: the same call kept, without blocking.</summary>
    ValueTask<bool> RecordAsync(TeamSpaceId teamSpaceId, AiCalled call, CancellationToken cancellationToken);

    /// <summary>The async twin of <see cref="Read"/>: the same calls given to the reader, read without blocking.</summary>
    ValueTask<bool> ReadAsync(TeamSpaceId teamSpaceId, DateTimeOffset since, Action<AiCallEntry> reader, CancellationToken cancellationToken);

    /// <summary>The async twin of <see cref="TeamSpaces"/>: the same team spaces, listed without blocking.</summary>
    ValueTask<IReadOnlyList<TeamSpaceId>> TeamSpacesAsync(CancellationToken cancellationToken);
}
