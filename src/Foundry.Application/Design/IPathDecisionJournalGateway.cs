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
    ValueTask RecordAsync(TeamSpaceId teamSpaceId, PathPatternDecided decided, CancellationToken cancellationToken);

    /// <summary>The decisions the team space's journal holds, in the order they were kept.</summary>
    ValueTask<IReadOnlyList<PathPatternDecided>> DecisionsAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken);
}
