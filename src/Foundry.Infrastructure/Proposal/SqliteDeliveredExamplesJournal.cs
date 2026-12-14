using System.Text.Json;
using Dapper;
using Foundry.Application.Proposal;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Stores;

namespace Foundry.Infrastructure.Proposal;

/// <summary>
/// The delivered examples journal of every team space in the SQLite database of the instance (FR-104, PRD §11 Audit, PRD
/// of the portal §12): one row of <c>delivered_examples</c> per opening or settlement, holding the very JSON line the file
/// mode appends (<see cref="FileDeliveredExamplesJournal"/>), in position order, never rewritten, so that both modes read
/// the same. A settlement row names its pull request, unique within its team space: a second settlement of the same
/// address is never kept, the check and the write being one statement. A row it cannot read (written by a later version)
/// is skipped and reported to <c>skipped</c>. No row holds a value of an example (NFR-02). A team space reads only its own
/// rows (§11 Isolation).
/// </summary>
public sealed class SqliteDeliveredExamplesJournal : IDeliveredExamplesJournalGateway
{
    private readonly SqliteStateDatabase database;
    private readonly Action<string> skipped;

    /// <param name="database">The database of the instance's state.</param>
    /// <param name="skipped">Told why a row was skipped; a warning on the standard error by default.</param>
    public SqliteDeliveredExamplesJournal(SqliteStateDatabase database, Action<string>? skipped = null)
    {
        this.database = database ?? throw new ArgumentNullException(nameof(database));
        this.skipped = skipped ?? StoreFiles.Warn;
    }

    public void Record(TeamSpaceId teamSpaceId, ExamplePullRequestOpened opened)
    {
        ArgumentNullException.ThrowIfNull(teamSpaceId);
        ArgumentNullException.ThrowIfNull(opened);
        // Typed: Dapper.AOT does not see the JSON source generator's types, and would leave an untyped value to reflection.
        string line = JsonSerializer.Serialize(OpenedLine.Of(opened), DeliveredExampleLineJson.Default.DeliveredExampleLine);
        using var connection = database.Open();
        connection.Execute("INSERT INTO delivered_examples (team_space, line) VALUES (@team, @line)", new { team = teamSpaceId.Value, line });
    }

    public bool Settle(TeamSpaceId teamSpaceId, PullRequestSettled settled)
    {
        ArgumentNullException.ThrowIfNull(teamSpaceId);
        ArgumentNullException.ThrowIfNull(settled);
        // Typed: Dapper.AOT does not see the JSON source generator's types, and would leave an untyped value to reflection.
        string line = JsonSerializer.Serialize(SettledLine.Of(settled), DeliveredExampleLineJson.Default.DeliveredExampleLine);
        using var connection = database.Open();
        return connection.Execute(
            "INSERT INTO delivered_examples (team_space, settled_address, line) VALUES (@team, @address, @line) "
            + "ON CONFLICT (team_space, settled_address) DO NOTHING",
            new { team = teamSpaceId.Value, address = settled.Address.Value, line }) == 1;
    }

    public ExampleDeliveries Journal(TeamSpaceId teamSpaceId)
    {
        ArgumentNullException.ThrowIfNull(teamSpaceId);
        using var connection = database.Open();
        List<object> lines = [.. connection.Query<string>("SELECT line FROM delivered_examples WHERE team_space = @team ORDER BY position", new { team = teamSpaceId.Value })
            .Select(Read).OfType<object>()];
        return new ExampleDeliveries(lines.OfType<ExamplePullRequestOpened>(), lines.OfType<PullRequestSettled>());
    }

    /// <summary>The team spaces that hold a journal, in ordinal order.</summary>
    public IReadOnlyList<TeamSpaceId> TeamSpaces()
    {
        using var connection = database.Open();
        return [.. connection.Query<string>("SELECT DISTINCT team_space FROM delivered_examples ORDER BY team_space").Select(name => new TeamSpaceId(name))];
    }

    /// <summary>The opening or the settlement a row keeps, or null when it cannot be read.</summary>
    private object? Read(string line)
    {
        try
        {
            return DeliveredExampleLine.Read(line);
        }
        catch (Exception unreadable) when (!StoreFiles.IsFatal(unreadable))
        {
            // Stryker disable once String : log text; the call itself is the tested "skipped and told" contract
            skipped(Printable.Of("Skipped an unreadable line of the delivered examples journal of the database: " + unreadable.Message));
            return null;
        }
    }
}
