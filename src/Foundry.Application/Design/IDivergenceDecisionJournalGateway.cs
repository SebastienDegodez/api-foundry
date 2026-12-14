using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Design;

/// <summary>
/// The divergence decisions of each team space, an append-only journal (E2.10, principle 1, PRD §11 Audit): a team space
/// reads only its own (§11 Isolation).
/// </summary>
public interface IDivergenceDecisionJournalGateway
{
    /// <summary>
    /// Keeps this decision in the team space's journal when what the journal holds (at most the <paramref name="limit"/>
    /// first, read as <see cref="Decisions"/> reads them) admits it, and answers whether it was kept. The read and the
    /// append are one step under the journal's lock, so that two replicas deciding at once never keep a repeated decision
    /// twice nor go past the limit; a refusal the check raises leaves the journal as it was.
    /// </summary>
    bool Record(TeamSpaceId teamSpaceId, DivergenceDecided decided, int limit, Func<IReadOnlyList<DivergenceDecided>, bool> admits);

    /// <summary>The decisions the team space's journal holds, in the order they were kept; at most the <paramref name="limit"/> first.</summary>
    IReadOnlyList<DivergenceDecided> Decisions(TeamSpaceId teamSpaceId, int limit);

    /// <summary>The async twin of <see cref="Record"/>: the same check and append under the journal's lock, without blocking.</summary>
    ValueTask<bool> RecordAsync(TeamSpaceId teamSpaceId, DivergenceDecided decided, int limit, Func<IReadOnlyList<DivergenceDecided>, bool> admits, CancellationToken cancellationToken);

    /// <summary>The async twin of <see cref="Decisions"/>: the same decisions, read without blocking.</summary>
    ValueTask<IReadOnlyList<DivergenceDecided>> DecisionsAsync(TeamSpaceId teamSpaceId, int limit, CancellationToken cancellationToken);
}
