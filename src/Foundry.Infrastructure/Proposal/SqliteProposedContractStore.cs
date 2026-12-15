using Foundry.Application.Proposal;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Stores;
using Microsoft.Data.Sqlite;

namespace Foundry.Infrastructure.Proposal;

/// <summary>
/// The contracts proposed from the traffic of every team space in the SQLite database of the instance (FR-107, PRD of the
/// portal §12), never forgotten: one row of <c>proposed_contracts</c> each, holding the very JSON document the file mode
/// writes (<see cref="FileProposedContractStore"/>), structure only, never a value of the traffic (NFR-02), so that both
/// modes read the same.
/// <para>
/// As in the file mode (<see cref="ProposedContractDocuments"/>), a <see cref="SaveAsync"/>, in one transaction that holds
/// the database's write lock, writes a contract never found only when no row of its id is kept (never overwriting it), and
/// refuses a found contract whose row changed or disappeared since.
/// </para>
/// </summary>
internal sealed class SqliteProposedContractStore : IProposedContractRepository, IProposedContractSpacesGateway
{
    private const string DocumentQuery = "SELECT document FROM proposed_contracts WHERE team_space = @team AND id = @id";

    private const string TeamSpacesQuery = "SELECT DISTINCT team_space FROM proposed_contracts ORDER BY team_space";

    private const string AllInQuery = "SELECT document FROM proposed_contracts WHERE team_space = @team ORDER BY id";

    private readonly SqliteStateDatabase database;
    private readonly ProposedContractDocuments documents;

    /// <param name="database">The database of the instance's state.</param>
    /// <param name="skipped">Told why a document was skipped; a warning on the standard error by default.</param>
    public SqliteProposedContractStore(SqliteStateDatabase database, Action<string>? skipped = null)
    {
        this.database = database ?? throw new ArgumentNullException(nameof(database));
        documents = new ProposedContractDocuments(skipped ?? StoreFiles.Warn);
    }

    public async ValueTask<ProposedContract?> FindAsync(ProposedContractId id, TeamSpaceId teamSpaceId, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(id);
        ArgumentNullException.ThrowIfNull(teamSpaceId);
        if (!FileProposedContractStore.IsDigest(id.Value))
        {
            return null;
        }

        await using var connection = await database.OpenAsync(cancellationToken).ConfigureAwait(false);
        var kept = await SqliteStateDatabase.RowsAsync(connection, null, DocumentQuery, reader => reader.GetString(0), cancellationToken,
            ("@team", teamSpaceId.Value), ("@id", id.Value)).ConfigureAwait(false);
        return documents.Found(kept.SingleOrDefault(), id, teamSpaceId);
    }

    public async ValueTask SaveAsync(ProposedContract contract, CancellationToken cancellationToken)
    {
        var (stored, document) = ProposedContractDocuments.Written(contract);
        await using var connection = await database.OpenAsync(cancellationToken).ConfigureAwait(false);
        await using var transaction = (SqliteTransaction)await connection.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);
        var current = (await SqliteStateDatabase.RowsAsync(connection, transaction, DocumentQuery, reader => reader.GetString(0), cancellationToken,
            ("@team", stored.TeamSpace), ("@id", stored.Id)).ConfigureAwait(false)).SingleOrDefault();
        if (!ProposedContractDocuments.MayWriteOver(contract, current))
        {
            return;
        }

        await SqliteStateDatabase.WriteAsync(transaction, WriteQuery(current), cancellationToken,
            ("@team", stored.TeamSpace), ("@id", stored.Id), ("@document", document)).ConfigureAwait(false);

        await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
        ProposedContractDocuments.Kept(contract, document);
    }

    private static string WriteQuery(string? current) => current is null
        ? "INSERT INTO proposed_contracts (team_space, id, document) VALUES (@team, @id, @document)"
        : "UPDATE proposed_contracts SET document = @document WHERE team_space = @team AND id = @id";

    public async ValueTask<IReadOnlyList<ProposedContract>> AllInAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(teamSpaceId);
        await using var connection = await database.OpenAsync(cancellationToken).ConfigureAwait(false);
        var kept = await SqliteStateDatabase.RowsAsync(connection, null, AllInQuery, reader => reader.GetString(0), cancellationToken,
            ("@team", teamSpaceId.Value)).ConfigureAwait(false);
        return documents.Recalled(kept, teamSpaceId);
    }

    /// <summary>The team spaces keeping proposed contracts, in ordinal order (EP-001-S15).</summary>
    public async ValueTask<IReadOnlyList<TeamSpaceId>> TeamSpacesAsync(CancellationToken cancellationToken)
    {
        await using var connection = await database.OpenAsync(cancellationToken).ConfigureAwait(false);
        var names = await SqliteStateDatabase.RowsAsync(connection, null, TeamSpacesQuery, reader => reader.GetString(0), cancellationToken).ConfigureAwait(false);
        return [.. names.Select(name => new TeamSpaceId(name))];
    }
}
