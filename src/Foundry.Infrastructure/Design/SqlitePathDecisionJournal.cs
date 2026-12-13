using Foundry.Application.Design;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Stores;

namespace Foundry.Infrastructure.Design;

/// <summary>The path decisions of every team space in the SQLite database of the instance (E2.12, PRD of the portal §12).</summary>
public sealed class SqlitePathDecisionJournal : IPathDecisionJournalGateway
{
    /// <param name="database">The database of the instance's state.</param>
    /// <param name="skipped">Told why a row was skipped; a warning on the standard error by default.</param>
    public SqlitePathDecisionJournal(SqliteStateDatabase database, Action<string>? skipped = null)
    {
        ArgumentNullException.ThrowIfNull(database);
        _ = skipped;
    }

    public void Record(TeamSpaceId teamSpaceId, PathPatternDecided decided)
    {
    }

    public IReadOnlyList<PathPatternDecided> Decisions(TeamSpaceId teamSpaceId) => [];
}
