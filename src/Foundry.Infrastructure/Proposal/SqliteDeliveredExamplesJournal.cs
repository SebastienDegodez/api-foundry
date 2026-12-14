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

    private const string InsertQuery = "INSERT INTO delivered_examples (team_space, line) VALUES (@team, @line)";

    private const string SettleQuery =
        "INSERT INTO delivered_examples (team_space, settled_address, line) VALUES (@team, @address, @line) "
        + "ON CONFLICT (team_space, settled_address) DO NOTHING";

    private const string JournalQuery = "SELECT line FROM delivered_examples WHERE team_space = @team ORDER BY position";
    private const string TeamSpacesQuery = "SELECT DISTINCT team_space FROM delivered_examples ORDER BY team_space";

    public void Record(TeamSpaceId teamSpaceId, ExamplePullRequestOpened opened)
    {
        ArgumentNullException.ThrowIfNull(teamSpaceId);
        ArgumentNullException.ThrowIfNull(opened);
        using var connection = database.Open();
        connection.Execute(InsertQuery, new { team = teamSpaceId.Value, line = OpenedText(opened) });
    }

    public async ValueTask RecordAsync(TeamSpaceId teamSpaceId, ExamplePullRequestOpened opened, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(teamSpaceId);
        ArgumentNullException.ThrowIfNull(opened);
        await using var connection = await database.OpenAsync(cancellationToken);
        await SqliteStateDatabase.ExecuteAsync(connection, InsertQuery, cancellationToken, ("@team", teamSpaceId.Value), ("@line", OpenedText(opened)));
    }

    public bool Settle(TeamSpaceId teamSpaceId, PullRequestSettled settled)
    {
        ArgumentNullException.ThrowIfNull(teamSpaceId);
        ArgumentNullException.ThrowIfNull(settled);
        string line = SettledText(settled);
        using var connection = database.Open();
        return connection.Execute(SettleQuery, new { team = teamSpaceId.Value, address = settled.Address.Value, line }) == 1;
    }

    public async ValueTask<bool> SettleAsync(TeamSpaceId teamSpaceId, PullRequestSettled settled, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(teamSpaceId);
        ArgumentNullException.ThrowIfNull(settled);
        await using var connection = await database.OpenAsync(cancellationToken);
        return await SqliteStateDatabase.ExecuteAsync(connection, SettleQuery, cancellationToken,
            ("@team", teamSpaceId.Value), ("@address", settled.Address.Value), ("@line", SettledText(settled))) == 1;
    }

    public ExampleDeliveries Journal(TeamSpaceId teamSpaceId)
    {
        ArgumentNullException.ThrowIfNull(teamSpaceId);
        using var connection = database.Open();
        return Deliveries(connection.Query<string>(JournalQuery, new { team = teamSpaceId.Value }));
    }

    public async ValueTask<ExampleDeliveries> JournalAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(teamSpaceId);
        await using var connection = await database.OpenAsync(cancellationToken);
        return Deliveries(await SqliteStateDatabase.RowsAsync(connection, null, JournalQuery, reader => reader.GetString(0), cancellationToken, ("@team", teamSpaceId.Value)));
    }

    /// <summary>The team spaces that hold a journal, in ordinal order.</summary>
    public IReadOnlyList<TeamSpaceId> TeamSpaces()
    {
        using var connection = database.Open();
        return [.. connection.Query<string>(TeamSpacesQuery).Select(name => new TeamSpaceId(name))];
    }

    public async ValueTask<IReadOnlyList<TeamSpaceId>> TeamSpacesAsync(CancellationToken cancellationToken)
    {
        await using var connection = await database.OpenAsync(cancellationToken);
        var names = await SqliteStateDatabase.RowsAsync(connection, null, TeamSpacesQuery, reader => reader.GetString(0), cancellationToken);
        return [.. names.Select(name => new TeamSpaceId(name))];
    }

    // Typed: Dapper.AOT does not see the JSON source generator's types, and would leave an untyped value to reflection.
    private static string OpenedText(ExamplePullRequestOpened opened) =>
        JsonSerializer.Serialize(OpenedLine.Of(opened), DeliveredExampleLineJson.Default.DeliveredExampleLine);

    private static string SettledText(PullRequestSettled settled) =>
        JsonSerializer.Serialize(SettledLine.Of(settled), DeliveredExampleLineJson.Default.DeliveredExampleLine);

    /// <summary>The openings and the settlements of the rows, those it cannot read left out.</summary>
    private ExampleDeliveries Deliveries(IEnumerable<string> rows)
    {
        List<object> lines = [.. rows.Select(Read).OfType<object>()];
        return new ExampleDeliveries(lines.OfType<ExamplePullRequestOpened>(), lines.OfType<PullRequestSettled>());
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
