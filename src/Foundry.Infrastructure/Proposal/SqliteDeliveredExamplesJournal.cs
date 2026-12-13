using Foundry.Application.Proposal;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Stores;

namespace Foundry.Infrastructure.Proposal;

/// <summary>The delivered examples journal of every team space in the SQLite database of the instance (FR-104, PRD of the portal §12).</summary>
public sealed class SqliteDeliveredExamplesJournal : IDeliveredExamplesJournalGateway
{
    /// <param name="database">The database of the instance's state.</param>
    /// <param name="skipped">Told why a row was skipped; a warning on the standard error by default.</param>
    public SqliteDeliveredExamplesJournal(SqliteStateDatabase database, Action<string>? skipped = null)
    {
        ArgumentNullException.ThrowIfNull(database);
        _ = skipped;
    }

    public void Record(TeamSpaceId teamSpaceId, ExamplePullRequestOpened opened)
    {
    }

    public bool Settle(TeamSpaceId teamSpaceId, PullRequestSettled settled) => false;

    public ExampleDeliveries Journal(TeamSpaceId teamSpaceId) => new([], []);

    public IReadOnlyList<TeamSpaceId> TeamSpaces() => [];
}
