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

    public void Record(TeamSpaceId teamSpaceId, ProposalItemDecided decided)
    {
        ArgumentNullException.ThrowIfNull(teamSpaceId);
        ArgumentNullException.ThrowIfNull(decided);
        var line = JournalLine.Of(decided);
        using var connection = database.Open();
        connection.Execute(
            "INSERT INTO decisions (team_space, proposal_id, operation, item_name, decision, reason, reviewer, decided_at) "
            + "VALUES (@team, @proposal, @operation, @item, @decision, @reason, @reviewer, @decidedAt)",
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

    public IReadOnlyList<ProposalItemDecided> Decisions(TeamSpaceId teamSpaceId)
    {
        ArgumentNullException.ThrowIfNull(teamSpaceId);
        using var connection = database.Open();
        return [.. connection.Query<DecisionRow>(
                "SELECT proposal_id AS ProposalId, operation AS Operation, item_name AS ItemName, decision AS Decision, reason AS Reason, "
                + "reviewer AS Reviewer, decided_at AS DecidedAt FROM decisions WHERE team_space = @team ORDER BY position",
                new { team = teamSpaceId.Value })
            .Select(Decided).OfType<ProposalItemDecided>()];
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
