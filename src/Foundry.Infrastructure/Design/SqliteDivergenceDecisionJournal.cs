using System.Text.Json;
using System.Text.Json.Serialization;
using Dapper;
using Foundry.Application.Design;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Stores;
using Microsoft.Data.Sqlite;

namespace Foundry.Infrastructure.Design;

/// <summary>
/// The divergence decisions of every team space in the SQLite database of the instance (E2.10, PRD §11 Audit, PRD of the
/// portal §12): one row of <c>divergence_decisions</c> per decision, appended in position order, never rewritten, with the
/// fields and texts of a line of the file mode's journal (<see cref="FileDivergenceDecisionJournal"/>), so that both modes
/// read the same. A decision is checked against what the journal holds and appended in one transaction that holds the
/// database's write lock: two requests deciding at once never keep a repeated decision twice. A row it cannot read (a
/// decision a later version wrote) is skipped and reported to <c>skipped</c>. A team space reads only its own decisions
/// (§11 Isolation).
/// </summary>
public sealed class SqliteDivergenceDecisionJournal : IDivergenceDecisionJournalGateway
{
    private const string DecisionsQuery =
        "SELECT api AS Api, version AS Version, operation AS Operation, part AS Part, location AS Location, field AS Field, rule AS Rule, "
        + "choice AS Choice, decider AS Decider, decided_at AS DecidedAt FROM divergence_decisions WHERE team_space = @team ORDER BY position";

    private const string InsertQuery =
        "INSERT INTO divergence_decisions (team_space, api, version, operation, part, location, field, rule, choice, decider, decided_at) "
        + "VALUES (@team, @api, @version, @operation, @part, @location, @field, @rule, @choice, @decider, @decidedAt)";

    private readonly SqliteStateDatabase database;
    private readonly Action<string> skipped;

    /// <param name="database">The database of the instance's state.</param>
    /// <param name="skipped">Told why a row was skipped; a warning on the standard error by default.</param>
    public SqliteDivergenceDecisionJournal(SqliteStateDatabase database, Action<string>? skipped = null)
    {
        this.database = database ?? throw new ArgumentNullException(nameof(database));
        this.skipped = skipped ?? StoreFiles.Warn;
    }

    public bool Record(TeamSpaceId teamSpaceId, DivergenceDecided decided, int limit, Func<IReadOnlyList<DivergenceDecided>, bool> admits)
    {
        ArgumentNullException.ThrowIfNull(teamSpaceId);
        ArgumentNullException.ThrowIfNull(decided);
        ArgumentNullException.ThrowIfNull(admits);
        var line = DivergenceLine.Of(decided);
        using var connection = database.Open();
        using var transaction = connection.BeginTransaction();
        if (!admits(Decided(connection.Query<DivergenceRow>(DecisionsQuery, new { team = teamSpaceId.Value }, transaction), limit)))
        {
            return false;
        }

        SqliteStateDatabase.Write(transaction, InsertQuery, Parameters(teamSpaceId, line));
        transaction.Commit();
        return true;
    }

    public async ValueTask<bool> RecordAsync(TeamSpaceId teamSpaceId, DivergenceDecided decided, int limit, Func<IReadOnlyList<DivergenceDecided>, bool> admits, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(teamSpaceId);
        ArgumentNullException.ThrowIfNull(decided);
        ArgumentNullException.ThrowIfNull(admits);
        var line = DivergenceLine.Of(decided);
        await using var connection = await database.OpenAsync(cancellationToken);
        await using var transaction = (SqliteTransaction)await connection.BeginTransactionAsync(cancellationToken);
        var rows = await SqliteStateDatabase.RowsAsync(connection, transaction, DecisionsQuery, RowOf, cancellationToken, ("@team", teamSpaceId.Value));
        if (!admits(Decided(rows, limit)))
        {
            return false;
        }

        await SqliteStateDatabase.WriteAsync(transaction, InsertQuery, cancellationToken, Parameters(teamSpaceId, line));
        await transaction.CommitAsync(cancellationToken);
        return true;
    }

    public IReadOnlyList<DivergenceDecided> Decisions(TeamSpaceId teamSpaceId, int limit)
    {
        ArgumentNullException.ThrowIfNull(teamSpaceId);
        using var connection = database.Open();
        return Decided(connection.Query<DivergenceRow>(DecisionsQuery, new { team = teamSpaceId.Value }), limit);
    }

    public async ValueTask<IReadOnlyList<DivergenceDecided>> DecisionsAsync(TeamSpaceId teamSpaceId, int limit, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(teamSpaceId);
        await using var connection = await database.OpenAsync(cancellationToken);
        return Decided(await SqliteStateDatabase.RowsAsync(connection, null, DecisionsQuery, RowOf, cancellationToken, ("@team", teamSpaceId.Value)), limit);
    }

    /// <summary>The parameters of the insert of one decision: the same for the synchronous and the asynchronous appends.</summary>
    private static (string Name, object Value)[] Parameters(TeamSpaceId teamSpaceId, DivergenceLine line) =>
    [
        ("@team", teamSpaceId.Value), ("@api", line.Api!), ("@version", line.Version!), ("@operation", line.Operation!), ("@part", line.Part!),
        ("@location", line.Location!), ("@field", JsonSerializer.Serialize([.. line.Field ?? []], DivergenceFieldJson.Default.ListString)),
        ("@rule", line.Rule!), ("@choice", line.Choice!), ("@decider", line.Decider!), ("@decidedAt", line.DecidedAt!),
    ];

    /// <summary>One row of the decisions query, read through ADO.NET by column position.</summary>
    private static DivergenceRow RowOf(SqliteDataReader reader) => new()
    {
        Api = reader.GetString(0),
        Version = reader.GetString(1),
        Operation = reader.GetString(2),
        Part = reader.GetString(3),
        Location = reader.GetString(4),
        Field = reader.GetString(5),
        Rule = reader.GetString(6),
        Choice = reader.GetString(7),
        Decider = reader.GetString(8),
        DecidedAt = reader.GetString(9),
    };

    /// <summary>The decisions of the rows, those it cannot read left out, at most the limit first.</summary>
    private List<DivergenceDecided> Decided(IEnumerable<DivergenceRow> rows, int limit) => [.. rows.Select(Decided).OfType<DivergenceDecided>().Take(limit)];

    private DivergenceDecided? Decided(DivergenceRow row)
    {
        try
        {
            return new DivergenceLine(row.Api, row.Version, row.Operation, row.Part, row.Location,
                JsonSerializer.Deserialize(row.Field, DivergenceFieldJson.Default.ListString), row.Rule, row.Choice, row.Decider, row.DecidedAt).Decided();
        }
        catch (Exception unreadable) when (unreadable is JsonException or FormatException or ArgumentException or InvalidOperationException)
        {
            // Stryker disable once String : log text; the call itself is the tested "skipped and told" contract
            skipped("an unreadable divergence decision of the database: " + unreadable.GetType().Name);
            return null;
        }
    }

    /// <summary>One row of the journal, as Dapper.AOT maps it at build time.</summary>
    internal sealed class DivergenceRow
    {
        public string Api { get; set; } = "";

        public string Version { get; set; } = "";

        public string Operation { get; set; } = "";

        public string Part { get; set; } = "";

        public string Location { get; set; } = "";

        public string Field { get; set; } = "[]";

        public string Rule { get; set; } = "";

        public string Choice { get; set; } = "";

        public string Decider { get; set; } = "";

        public string DecidedAt { get; set; } = "";
    }
}

/// <summary>The path of the field of a divergence decision as a JSON array of names, generated at build time (Native AOT).</summary>
[JsonSerializable(typeof(List<string>))]
internal sealed partial class DivergenceFieldJson : JsonSerializerContext;
