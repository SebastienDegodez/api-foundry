using Foundry.Application.Shared;
using System.Text.Json;
using Foundry.Application.Proposal;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Stores;

namespace Foundry.Infrastructure.Proposal;

/// <summary>
/// The decision journal of every team space in the PostgreSQL database of the instance (E1.13, PRD §11 Audit, PRD of the
/// portal §12), shared by every replica: one row of <c>decisions</c> per decision, appended in position order, never
/// rewritten, with the fields and texts of a line of the file mode's journal (<see cref="FileDecisionJournal"/>), so that
/// the three modes read the same. An append takes no lock: two decisions recorded at once by two replicas may take their
/// positions in either order, and no reading resumes from a position (design D4). A row it cannot read (a decision a later
/// version wrote) is skipped and reported to <c>skipped</c>. A team space reads only its own decisions (§11 Isolation).
/// </summary>
internal sealed class PostgresDecisionJournal : IDecisionJournalGateway
{
    private const string InsertQuery =
        "INSERT INTO decisions (team_space, proposal_id, operation, item_name, decision, reason, reviewer, decided_at) "
        + "VALUES (@team, @proposal, @operation, @item, @decision, @reason, @reviewer, @decidedAt)";

    private const string DecisionsQuery =
        "SELECT proposal_id, operation, item_name, decision, reason, reviewer, decided_at FROM decisions WHERE team_space = @team ORDER BY position";

    private readonly PostgresStateDatabase database;
    private readonly Action<string> skipped;

    /// <param name="database">The database of the instance's state.</param>
    /// <param name="skipped">Told why a row was skipped; a warning on the standard error by default.</param>
    public PostgresDecisionJournal(PostgresStateDatabase database, Action<string>? skipped = null)
    {
        this.database = database ?? throw new ArgumentNullException(nameof(database));
        this.skipped = skipped ?? StoreFiles.Warn;
    }

    public async ValueTask RecordAsync(TeamSpaceId teamSpaceId, ProposalItemDecided decided, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(teamSpaceId);
        ArgumentNullException.ThrowIfNull(decided);
        var line = JournalLine.Of(decided);
        await using var connection = await database.OpenAsync(cancellationToken).ConfigureAwait(false);
        await PostgresStateDatabase.ExecuteAsync(connection, InsertQuery, cancellationToken,
            ("@team", teamSpaceId.Value), ("@proposal", line.ProposalId), ("@operation", line.Operation), ("@item", line.ItemName),
            ("@decision", line.Decision), ("@reason", line.Reason), ("@reviewer", line.Reviewer), ("@decidedAt", line.DecidedAt)).ConfigureAwait(false);
    }

    public async ValueTask<IReadOnlyList<ProposalItemDecided>> DecisionsAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(teamSpaceId);
        await using var connection = await database.OpenAsync(cancellationToken).ConfigureAwait(false);
        var lines = await PostgresStateDatabase.RowsAsync(connection, null, DecisionsQuery,
            reader => new JournalLine(reader.GetString(0), reader.GetString(1), reader.GetString(2), reader.GetString(3), reader.GetString(4),
                reader.GetString(5), reader.GetString(6)),
            cancellationToken, ("@team", teamSpaceId.Value)).ConfigureAwait(false);
        return [.. lines.Select(Decided).OfType<ProposalItemDecided>()];
    }

    private ProposalItemDecided? Decided(JournalLine line)
    {
        try
        {
            return line.Decided();
        }
        catch (Exception unreadable) when (unreadable is JsonException or FormatException or ArgumentException or InvalidOperationException)
        {
            // Stryker disable once String : log text; the call itself is the tested "skipped and told" contract
            skipped(Printable.Of("an unreadable decision of the database: " + unreadable.Message));
            return null;
        }
    }
}
