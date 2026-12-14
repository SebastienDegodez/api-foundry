using System.Text.Json;
using Dapper;
using Microsoft.Data.Sqlite;
using Foundry.Application.Shared.ContractAudits;
using Foundry.Domain.Contract;
using Foundry.Application.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Stores;

namespace Foundry.Infrastructure.ContractAudits;

/// <summary>
/// The last audit of each contract of every team space, and the repository its git audits were read from, in the SQLite
/// database of the instance (E1.9, PRD of the portal §12): one row of <c>contract_audits</c> per team space, holding the
/// very JSON document the file mode writes (<see cref="FileContractAudits"/>), so that both modes read the same. Each
/// change reads the document and writes the next one in one transaction that holds the database's write lock, with the
/// same rule as the file mode: no change is lost, and a reader sees the former or the next document whole. A document it
/// cannot read (written by a later version) counts as no audit and is reported to <c>skipped</c>: the next audit writes it
/// again. A team space reads only its own document (§11 Isolation).
/// </summary>
public sealed class SqliteContractAudits : IContractAuditsGateway
{
    private const string DocumentQuery = "SELECT document FROM contract_audits WHERE team_space = @team";

    private const string ReplaceQuery =
        "INSERT INTO contract_audits (team_space, document) VALUES (@team, @document) ON CONFLICT (team_space) DO UPDATE SET document = excluded.document";

    private readonly SqliteStateDatabase database;
    private readonly Action<string> skipped;

    /// <param name="database">The database of the instance's state.</param>
    /// <param name="skipped">Told why a document was ignored; a warning on the standard error by default.</param>
    public SqliteContractAudits(SqliteStateDatabase database, Action<string>? skipped = null)
    {
        this.database = database ?? throw new ArgumentNullException(nameof(database));
        this.skipped = skipped ?? StoreFiles.Warn;
    }

    public void Replace(TeamSpaceId teamSpaceId, SourceKind source, RepositoryName? readFrom, IReadOnlyList<ContractAudited> audited)
    {
        ArgumentNullException.ThrowIfNull(teamSpaceId);
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(audited);
        using var connection = database.Open();
        using var transaction = connection.BeginTransaction();
        var current = connection.QuerySingleOrDefault<string>(DocumentQuery, new { team = teamSpaceId.Value }, transaction);
        var next = FileContractAudits.Replaced(Read(current), source, readFrom, audited);
        SqliteStateDatabase.Write(transaction, ReplaceQuery,
            ("@team", teamSpaceId.Value), ("@document", JsonSerializer.Serialize(StoredAudits.Of(next), StoredAuditsJson.Default.StoredAudits)));
        transaction.Commit();
    }

    public AuditsKept Kept(TeamSpaceId teamSpaceId)
    {
        ArgumentNullException.ThrowIfNull(teamSpaceId);
        using var connection = database.Open();
        return Read(connection.QuerySingleOrDefault<string>(DocumentQuery, new { team = teamSpaceId.Value }));
    }

    public async ValueTask ReplaceAsync(
        TeamSpaceId teamSpaceId, SourceKind source, RepositoryName? readFrom, IReadOnlyList<ContractAudited> audited, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(teamSpaceId);
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(audited);
        await using var connection = await database.OpenAsync(cancellationToken).ConfigureAwait(false);
        await using var transaction = (SqliteTransaction)await connection.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);
        var current = (await SqliteStateDatabase.RowsAsync(connection, transaction, DocumentQuery, row => row.GetString(0), cancellationToken,
            ("@team", teamSpaceId.Value)).ConfigureAwait(false)).SingleOrDefault();
        var next = FileContractAudits.Replaced(Read(current), source, readFrom, audited);
        await SqliteStateDatabase.WriteAsync(transaction, ReplaceQuery, cancellationToken,
            ("@team", teamSpaceId.Value), ("@document", JsonSerializer.Serialize(StoredAudits.Of(next), StoredAuditsJson.Default.StoredAudits))).ConfigureAwait(false);
        await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
    }

    public async ValueTask<AuditsKept> KeptAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(teamSpaceId);
        await using var connection = await database.OpenAsync(cancellationToken).ConfigureAwait(false);
        var document = (await SqliteStateDatabase.RowsAsync(connection, null, DocumentQuery, row => row.GetString(0), cancellationToken,
            ("@team", teamSpaceId.Value)).ConfigureAwait(false)).SingleOrDefault();
        return Read(document);
    }

    /// <summary>The audits a document keeps; none without one, or when it cannot be read.</summary>
    private AuditsKept Read(string? document)
    {
        if (document is null)
        {
            return StoredAudits.None;
        }

        try
        {
            return JsonSerializer.Deserialize(document, StoredAuditsJson.Default.StoredAudits)?.Kept() ?? StoredAudits.None;
        }
        catch (Exception unreadable) when (!StoreFiles.IsFatal(unreadable))
        {
            // Stryker disable once String : log text; the call itself is the tested "skipped and told" contract
            skipped(Printable.Of("Ignored the unreadable audits of the database: " + unreadable.Message));
            return StoredAudits.None;
        }
    }
}
