using System.Text.Json;
using Dapper;
using Foundry.Application.Proposal;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Stores;

namespace Foundry.Infrastructure.Proposal;

/// <summary>
/// The decision journal of every team space in the SQLite database of the instance (E1.13, PRD §11 Audit, PRD of the
/// portal §12): one row of <c>decisions</c> per decision, appended in position order, never rewritten, with the fields and
/// texts of a line of the file mode's journal (<see cref="FileDecisionJournal"/>), so that both modes read the same. A row
/// it cannot read (a decision a later version wrote) is skipped and reported to <c>skipped</c>. A team space reads only its
/// own decisions (§11 Isolation).
/// </summary>
public sealed class SqliteDecisionJournal : IDecisionJournalGateway
{
    private readonly SqliteStateDatabase database;
    private readonly Action<string> skipped;

    /// <param name="database">The database of the instance's state.</param>
    /// <param name="skipped">Told why a row was skipped; a warning on the standard error by default.</param>
    public SqliteDecisionJournal(SqliteStateDatabase database, Action<string>? skipped = null)
    {
        this.database = database ?? throw new ArgumentNullException(nameof(database));
        this.skipped = skipped ?? StoreFiles.Warn;
    }

    private const string InsertQuery =
        "INSERT INTO decisions (team_space, proposal_id, operation, item_name, decision, reason, reviewer, decided_at) "
        + "VALUES (@team, @proposal, @operation, @item, @decision, @reason, @reviewer, @decidedAt)";

    private const string DecisionsQuery =
        "SELECT proposal_id AS ProposalId, operation AS Operation, item_name AS ItemName, decision AS Decision, reason AS Reason, "
        + "reviewer AS Reviewer, decided_at AS DecidedAt FROM decisions WHERE team_space = @team ORDER BY position";

    public void Record(TeamSpaceId teamSpaceId, ProposalItemDecided decided)
    {
        ArgumentNullException.ThrowIfNull(teamSpaceId);
        ArgumentNullException.ThrowIfNull(decided);
        var line = JournalLine.Of(decided);
        using var connection = database.Open();
        connection.Execute(
            InsertQuery,
            new
            {
                team = teamSpaceId.Value,
                proposal = line.ProposalId,
                operation = line.Operation,
                item = line.ItemName,
                decision = line.Decision,
                reason = line.Reason,
                reviewer = line.Reviewer,
                decidedAt = line.DecidedAt,
            });
    }

    public async ValueTask RecordAsync(TeamSpaceId teamSpaceId, ProposalItemDecided decided, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(teamSpaceId);
        ArgumentNullException.ThrowIfNull(decided);
        var line = JournalLine.Of(decided);
        await using var connection = await database.OpenAsync(cancellationToken);
        await SqliteStateDatabase.ExecuteAsync(connection, InsertQuery, cancellationToken,
            ("@team", teamSpaceId.Value), ("@proposal", line.ProposalId), ("@operation", line.Operation), ("@item", line.ItemName),
            ("@decision", line.Decision), ("@reason", line.Reason), ("@reviewer", line.Reviewer), ("@decidedAt", line.DecidedAt));
    }

    public IReadOnlyList<ProposalItemDecided> Decisions(TeamSpaceId teamSpaceId)
    {
        ArgumentNullException.ThrowIfNull(teamSpaceId);
        using var connection = database.Open();
        return [.. connection.Query<DecisionRow>(DecisionsQuery, new { team = teamSpaceId.Value })
            .Select(Decided).OfType<ProposalItemDecided>()];
    }

    public async ValueTask<IReadOnlyList<ProposalItemDecided>> DecisionsAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(teamSpaceId);
        await using var connection = await database.OpenAsync(cancellationToken);
        var rows = await SqliteStateDatabase.RowsAsync(connection, null, DecisionsQuery,
            reader => new DecisionRow
            {
                ProposalId = reader.GetString(0),
                Operation = reader.GetString(1),
                ItemName = reader.GetString(2),
                Decision = reader.GetString(3),
                Reason = reader.GetString(4),
                Reviewer = reader.GetString(5),
                DecidedAt = reader.GetString(6),
            },
            cancellationToken, ("@team", teamSpaceId.Value));
        return [.. rows.Select(Decided).OfType<ProposalItemDecided>()];
    }

    private ProposalItemDecided? Decided(DecisionRow row)
    {
        try
        {
            return new JournalLine(row.ProposalId, row.Operation, row.ItemName, row.Decision, row.Reason, row.Reviewer, row.DecidedAt).Decided();
        }
        catch (Exception unreadable) when (unreadable is JsonException or FormatException or ArgumentException or InvalidOperationException)
        {
            // Stryker disable once String : log text; the call itself is the tested "skipped and told" contract
            skipped(Printable.Of("an unreadable decision of the database: " + unreadable.Message));
            return null;
        }
    }

    /// <summary>One row of the journal, as Dapper.AOT maps it at build time.</summary>
    internal sealed class DecisionRow
    {
        public string ProposalId { get; set; } = "";

        public string Operation { get; set; } = "";

        public string ItemName { get; set; } = "";

        public string Decision { get; set; } = "";

        public string Reason { get; set; } = "";

        public string Reviewer { get; set; } = "";

        public string DecidedAt { get; set; } = "";
    }
}
