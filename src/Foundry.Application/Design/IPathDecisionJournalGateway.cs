using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Design;

/// <summary>
/// The path decisions of each team space, an append-only journal (E2.12, PRD §11 Audit): a team space reads only its own
/// (§11 Isolation).
/// </summary>
public interface IPathDecisionJournalGateway
{
    /// <summary>Keeps this decision in the team space's journal.</summary>
    void Record(TeamSpaceId teamSpaceId, PathPatternDecided decided);

    /// <summary>The decisions the team space's journal holds, in the order they were kept.</summary>
    IReadOnlyList<PathPatternDecided> Decisions(TeamSpaceId teamSpaceId);

    /// <summary>The async twin of <see cref="Record"/>: the same decision kept, without blocking.</summary>
    ValueTask RecordAsync(TeamSpaceId teamSpaceId, PathPatternDecided decided, CancellationToken cancellationToken);

    /// <summary>The async twin of <see cref="Decisions"/>: the same decisions, read without blocking.</summary>
    ValueTask<IReadOnlyList<PathPatternDecided>> DecisionsAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken);
}
