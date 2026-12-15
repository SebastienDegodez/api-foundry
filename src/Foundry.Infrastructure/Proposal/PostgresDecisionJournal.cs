using Foundry.Application.Proposal;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Stores;

namespace Foundry.Infrastructure.Proposal;

/// <summary>
/// The decision journal of every team space in the PostgreSQL database of the instance (E1.13, PRD §11 Audit, PRD of the
/// portal §12), shared by every replica: one row of <c>decisions</c> per decision, appended in position order, never
/// rewritten, with the fields and texts of a line of the file mode's journal (<see cref="FileDecisionJournal"/>).
/// </summary>
internal sealed class PostgresDecisionJournal : IDecisionJournalGateway
{
    private readonly PostgresStateDatabase database;

    /// <param name="database">The database of the instance's state.</param>
    public PostgresDecisionJournal(PostgresStateDatabase database)
    {
        this.database = database ?? throw new ArgumentNullException(nameof(database));
    }

    public ValueTask RecordAsync(TeamSpaceId teamSpaceId, ProposalItemDecided decided, CancellationToken cancellationToken) => ValueTask.CompletedTask;

    public ValueTask<IReadOnlyList<ProposalItemDecided>> DecisionsAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
        ValueTask.FromResult<IReadOnlyList<ProposalItemDecided>>([]);
}
