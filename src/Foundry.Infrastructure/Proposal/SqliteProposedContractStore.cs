using System.Runtime.CompilerServices;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Dapper;
using Foundry.Application.Proposal;
using Foundry.Application.Shared.Proposal;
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
/// As in the file mode, the id is the SHA-256 of the contract's document (any other id names none); a <see cref="Find"/>
/// rebuilds a contract of its own and remembers the digest of the document it read; a <see cref="Save"/>, in one
/// transaction that holds the database's write lock, writes a contract never found only when no row of its id is kept
/// (never overwriting it), and refuses with <see cref="ProposalChangedMeanwhileException"/> a found contract whose row
/// changed or disappeared since; a document longer than <see cref="FileProposedContractStore.MaximumDocumentBytes"/> once
/// written is refused, as in the file mode. A document that is not JSON or invalid reads as absent and is reported to
/// <c>skipped</c>. A team space reads only its own contracts (P-I4, §11 Isolation).
/// </para>
/// </summary>
public sealed class SqliteProposedContractStore : IProposedContractRepository, IProposedContractSpacesGateway
{
    private const string DocumentQuery = "SELECT document FROM proposed_contracts WHERE team_space = @team AND id = @id";

    private const string TeamSpacesQuery = "SELECT DISTINCT team_space FROM proposed_contracts ORDER BY team_space";

    private const string AllInQuery = "SELECT document FROM proposed_contracts WHERE team_space = @team ORDER BY id";

    // The digest of the document each contract was found from, by identity: gone with the contract.
    private static readonly ConditionalWeakTable<ProposedContract, string> LoadedFrom = [];

    private readonly SqliteStateDatabase database;
    private readonly Action<string> skipped;

    /// <param name="database">The database of the instance's state.</param>
    /// <param name="skipped">Told why a document was skipped; a warning on the standard error by default.</param>
    public SqliteProposedContractStore(SqliteStateDatabase database, Action<string>? skipped = null)
    {
        this.database = database ?? throw new ArgumentNullException(nameof(database));
        this.skipped = skipped ?? StoreFiles.Warn;
    }

    public ProposedContract? Find(ProposedContractId id, TeamSpaceId teamSpaceId)
    {
        ArgumentNullException.ThrowIfNull(id);
        ArgumentNullException.ThrowIfNull(teamSpaceId);
        if (!FileProposedContractStore.IsDigest(id.Value))
        {
            return null;
        }

        using var connection = database.Open();
        var contract = Load(connection.QuerySingleOrDefault<string>(DocumentQuery, new { team = teamSpaceId.Value, id = id.Value }));
        return contract is not null && contract.IsIdentifiedBy(id, teamSpaceId) ? contract : null;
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
        var documents = await SqliteStateDatabase.RowsAsync(connection, null, DocumentQuery, reader => reader.GetString(0), cancellationToken,
            ("@team", teamSpaceId.Value), ("@id", id.Value)).ConfigureAwait(false);
        var contract = Load(documents.SingleOrDefault());
        return contract is not null && contract.IsIdentifiedBy(id, teamSpaceId) ? contract : null;
    }

    public void Save(ProposedContract contract)
    {
        var (stored, document) = Written(contract);
        using var connection = database.Open();
        using var transaction = connection.BeginTransaction();
        var current = connection.QuerySingleOrDefault<string>(DocumentQuery, new { team = stored.TeamSpace, id = stored.Id }, transaction);
        if (!MayWriteOver(contract, current))
        {
            return;
        }

        SqliteStateDatabase.Write(transaction, WriteQuery(current),
            ("@team", stored.TeamSpace), ("@id", stored.Id), ("@document", document));

        transaction.Commit();
        LoadedFrom.AddOrUpdate(contract, Digest(document));
    }

    public async ValueTask SaveAsync(ProposedContract contract, CancellationToken cancellationToken)
    {
        var (stored, document) = Written(contract);
        await using var connection = await database.OpenAsync(cancellationToken).ConfigureAwait(false);
        await using var transaction = (SqliteTransaction)await connection.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);
        var current = (await SqliteStateDatabase.RowsAsync(connection, transaction, DocumentQuery, reader => reader.GetString(0), cancellationToken,
            ("@team", stored.TeamSpace), ("@id", stored.Id)).ConfigureAwait(false)).SingleOrDefault();
        if (!MayWriteOver(contract, current))
        {
            return;
        }

        await SqliteStateDatabase.WriteAsync(transaction, WriteQuery(current), cancellationToken,
            ("@team", stored.TeamSpace), ("@id", stored.Id), ("@document", document)).ConfigureAwait(false);

        await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
        LoadedFrom.AddOrUpdate(contract, Digest(document));
    }

    private static string WriteQuery(string? current) => current is null
        ? "INSERT INTO proposed_contracts (team_space, id, document) VALUES (@team, @id, @document)"
        : "UPDATE proposed_contracts SET document = @document WHERE team_space = @team AND id = @id";

    /// <summary>The contract as it is stored and the document written for it, refused when its id is no digest or it is too long.</summary>
    private static (StoredProposedContract Stored, string Document) Written(ProposedContract contract)
    {
        ArgumentNullException.ThrowIfNull(contract);
        var stored = StoredProposedContract.Of(contract);
        if (!FileProposedContractStore.IsDigest(stored.Id))
        {
            // Stryker disable once String : exception message, read by no behaviour
            throw new ArgumentException("A proposed contract is identified by the SHA-256 of its document, not " + stored.Id, nameof(contract));
        }

        var document = JsonSerializer.Serialize(stored, StoredProposedContractJson.Documents.StoredProposedContract);
        var length = Encoding.UTF8.GetByteCount(document);
        if (length > FileProposedContractStore.MaximumDocumentBytes)
        {
            // Stryker disable once String : exception message, read by no behaviour
            throw new InvalidOperationException(
                $"The proposed contract {stored.Id} is {length} bytes long once written: the store keeps at most {FileProposedContractStore.MaximumDocumentBytes} bytes a contract");
        }

        return (stored, document);
    }

    public IReadOnlyList<ProposedContract> AllIn(TeamSpaceId teamSpaceId)
    {
        ArgumentNullException.ThrowIfNull(teamSpaceId);
        using var connection = database.Open();
        return Recalled(connection.Query<string>(AllInQuery, new { team = teamSpaceId.Value }), teamSpaceId);
    }

    public async ValueTask<IReadOnlyList<ProposedContract>> AllInAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(teamSpaceId);
        await using var connection = await database.OpenAsync(cancellationToken).ConfigureAwait(false);
        var documents = await SqliteStateDatabase.RowsAsync(connection, null, AllInQuery, reader => reader.GetString(0), cancellationToken,
            ("@team", teamSpaceId.Value)).ConfigureAwait(false);
        return Recalled(documents, teamSpaceId);
    }

    private IReadOnlyList<ProposedContract> Recalled(IEnumerable<string> documents, TeamSpaceId teamSpaceId) =>
        [.. documents.Select(Load).OfType<ProposedContract>().Where(contract => contract.BelongsTo(teamSpaceId))];

    /// <summary>The team spaces keeping proposed contracts, in ordinal order (EP-001-S15).</summary>
    public IReadOnlyList<TeamSpaceId> TeamSpaces()
    {
        using var connection = database.Open();
        return [.. connection.Query<string>(TeamSpacesQuery).Select(name => new TeamSpaceId(name))];
    }

    public async ValueTask<IReadOnlyList<TeamSpaceId>> TeamSpacesAsync(CancellationToken cancellationToken)
    {
        await using var connection = await database.OpenAsync(cancellationToken).ConfigureAwait(false);
        var names = await SqliteStateDatabase.RowsAsync(connection, null, TeamSpacesQuery, reader => reader.GetString(0), cancellationToken).ConfigureAwait(false);
        return [.. names.Select(name => new TeamSpaceId(name))];
    }

    /// <summary>
    /// Whether the contract may be written over what the row holds now: a contract never found only where no row is (an
    /// equal one kept meanwhile stays as it is); a found one only over the very document it was found from.
    /// </summary>
    private static bool MayWriteOver(ProposedContract contract, string? current)
    {
        if (!LoadedFrom.TryGetValue(contract, out var loaded))
        {
            return current is null;
        }

        if (current is null || Digest(current) != loaded)
        {
            throw new ProposalChangedMeanwhileException();
        }

        return true;
    }

    private ProposedContract? Load(string? document)
    {
        if (document is null)
        {
            return null;
        }

        try
        {
            var contract = (JsonSerializer.Deserialize(document, StoredProposedContractJson.Documents.StoredProposedContract)
                ?? throw new JsonException("an empty document")).Contract();
            LoadedFrom.AddOrUpdate(contract, Digest(document));
            return contract;
        }
        catch (Exception unreadable) when (!StoreFiles.IsFatal(unreadable))
        {
            // Stryker disable once String : log text; the call itself is the tested "skipped and told" contract
            skipped(Printable.Of("Skipped an unreadable proposed contract of the database: " + unreadable.Message));
            return null;
        }
    }

    private static string Digest(string document) => Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(document)));
}
