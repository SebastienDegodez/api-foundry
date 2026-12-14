using System.Globalization;
using System.Runtime.CompilerServices;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Dapper;
using Foundry.Application.Proposal;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Stores;
using Microsoft.Data.Sqlite;

namespace Foundry.Infrastructure.Proposal;

/// <summary>
/// The proposals of every team space in the SQLite database of the instance (EP-008-S06, PRD of the portal §12): one row of
/// <c>proposals</c> each, holding the very JSON document the file mode writes (<see cref="FileProposalStore"/>) with the
/// time it was first saved, so that both modes read the same.
/// <para>
/// As in the file mode, every <see cref="Find"/> rebuilds a proposal of its own and remembers the digest of the document it
/// read; a <see cref="Save"/>, in one transaction that holds the database's write lock, refuses with
/// <see cref="ProposalChangedMeanwhileException"/> a proposal whose row changed or disappeared since it was loaded, and
/// keeps the first submission time of a proposal saved again; a document longer than
/// <see cref="FileProposalStore.MaximumDocumentBytes"/> once written is refused, as in the file mode. A document that is not JSON or invalid reads as absent and
/// is reported to <c>skipped</c>. A team space reads only its own proposals (P-I4, §11 Isolation).
/// </para>
/// <see cref="ForgetSubmittedBefore"/> deletes the rows of the proposals first submitted before a time (the same retention
/// as the file mode, PRD §11 Données, H3, decision Q2 of #617).
/// </summary>
public sealed class SqliteProposalStore : IProposalRepository, IKeptProposalsGateway
{
    private const string DocumentQuery = "SELECT document FROM proposals WHERE team_space = @team AND id = @id";

    private const string AllInQuery = "SELECT document FROM proposals WHERE team_space = @team";

    // The digest of the document each proposal was loaded from, by identity: gone with the proposal.
    private static readonly ConditionalWeakTable<Domain.Proposal.Proposal, string> LoadedFrom = [];

    private readonly SqliteStateDatabase database;
    private readonly TimeProvider time;
    private readonly Action<string> skipped;

    /// <param name="database">The database of the instance's state.</param>
    /// <param name="time">The clock stamping the first save of a proposal.</param>
    /// <param name="skipped">Told why a document was skipped; a warning on the standard error by default.</param>
    public SqliteProposalStore(SqliteStateDatabase database, TimeProvider? time = null, Action<string>? skipped = null)
    {
        this.database = database ?? throw new ArgumentNullException(nameof(database));
        this.time = time ?? TimeProvider.System;
        this.skipped = skipped ?? StoreFiles.Warn;
    }

    public Domain.Proposal.Proposal? Find(ProposalId id, TeamSpaceId teamSpaceId)
    {
        ArgumentNullException.ThrowIfNull(id);
        ArgumentNullException.ThrowIfNull(teamSpaceId);
        using var connection = database.Open();
        var proposal = Load(connection.QuerySingleOrDefault<string>(DocumentQuery, new { team = teamSpaceId.Value, id = id.Value }))?.Proposal;
        return proposal is not null && proposal.IsIdentifiedBy(id, teamSpaceId) ? proposal : null;
    }

    public async ValueTask<Domain.Proposal.Proposal?> FindAsync(ProposalId id, TeamSpaceId teamSpaceId, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(id);
        ArgumentNullException.ThrowIfNull(teamSpaceId);
        await using var connection = await database.OpenAsync(cancellationToken).ConfigureAwait(false);
        var documents = await SqliteStateDatabase.RowsAsync(connection, null, DocumentQuery, reader => reader.GetString(0), cancellationToken,
            ("@team", teamSpaceId.Value), ("@id", id.Value)).ConfigureAwait(false);
        var proposal = Load(documents.SingleOrDefault())?.Proposal;
        return proposal is not null && proposal.IsIdentifiedBy(id, teamSpaceId) ? proposal : null;
    }

    public void Save(Domain.Proposal.Proposal proposal)
    {
        ArgumentNullException.ThrowIfNull(proposal);
        var stored = StoredProposal.Of(proposal, DateTimeOffset.UnixEpoch);
        LoadedFrom.TryGetValue(proposal, out var loaded);
        using var connection = database.Open();
        using var transaction = connection.BeginTransaction();
        var current = connection.QuerySingleOrDefault<string>(DocumentQuery, new { team = stored.TeamSpace, id = stored.Id }, transaction);
        var (submittedAt, document) = Next(stored, loaded, current);
        SqliteStateDatabase.Write(transaction, WriteQuery(current), ("@team", stored.TeamSpace), ("@id", stored.Id),
            ("@submitted", submittedAt.UtcTicks), ("@document", document));

        transaction.Commit();
        LoadedFrom.AddOrUpdate(proposal, Digest(document));
    }

    public async ValueTask SaveAsync(Domain.Proposal.Proposal proposal, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(proposal);
        var stored = StoredProposal.Of(proposal, DateTimeOffset.UnixEpoch);
        LoadedFrom.TryGetValue(proposal, out var loaded);
        await using var connection = await database.OpenAsync(cancellationToken).ConfigureAwait(false);
        await using var transaction = (SqliteTransaction)await connection.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);
        var current = (await SqliteStateDatabase.RowsAsync(connection, transaction, DocumentQuery, reader => reader.GetString(0), cancellationToken,
            ("@team", stored.TeamSpace), ("@id", stored.Id)).ConfigureAwait(false)).SingleOrDefault();
        var (submittedAt, document) = Next(stored, loaded, current);
        await SqliteStateDatabase.WriteAsync(transaction, WriteQuery(current), cancellationToken, ("@team", stored.TeamSpace), ("@id", stored.Id),
            ("@submitted", submittedAt.UtcTicks), ("@document", document)).ConfigureAwait(false);

        await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
        LoadedFrom.AddOrUpdate(proposal, Digest(document));
    }

    private static string WriteQuery(string? current) => current is null
        ? "INSERT INTO proposals (team_space, id, submitted_at, document) VALUES (@team, @id, @submitted, @document)"
        : "UPDATE proposals SET submitted_at = @submitted, document = @document WHERE team_space = @team AND id = @id";

    /// <summary>
    /// The first submission time and the document to write over the row now kept, for the synchronous and the asynchronous
    /// saves: refused when the proposal was loaded from a row that changed or disappeared since, or when too long.
    /// </summary>
    private (DateTimeOffset SubmittedAt, string Document) Next(StoredProposal stored, string? loaded, string? current)
    {
        if (loaded is not null && (current is null || Digest(current) != loaded))
        {
            throw new ProposalChangedMeanwhileException();
        }

        var submittedAt = (current is null ? null : Parsed(current))?.Submitted() ?? time.GetUtcNow();
        var document = JsonSerializer.Serialize(
            stored with { SubmittedAt = submittedAt.ToUniversalTime().ToString("O", CultureInfo.InvariantCulture) },
            StoredProposalJson.Documents.StoredProposal);
        var length = Encoding.UTF8.GetByteCount(document);
        if (length > FileProposalStore.MaximumDocumentBytes)
        {
            // Stryker disable once String : exception message, read by no behaviour
            throw new InvalidOperationException(
                $"The proposal {stored.Id} is {length} bytes long once written: the store keeps at most {FileProposalStore.MaximumDocumentBytes} bytes a proposal");
        }

        return (submittedAt, document);
    }

    /// <summary>
    /// The proposals of that team space in the order they were first submitted; two submitted at the same time in the order
    /// of the SHA-256 of their ids, as the file mode lists them.
    /// </summary>
    public IReadOnlyList<Domain.Proposal.Proposal> AllIn(TeamSpaceId teamSpaceId)
    {
        ArgumentNullException.ThrowIfNull(teamSpaceId);
        using var connection = database.Open();
        return Ordered(connection.Query<string>(AllInQuery, new { team = teamSpaceId.Value }), teamSpaceId);
    }

    private IReadOnlyList<Domain.Proposal.Proposal> Ordered(IEnumerable<string> documents, TeamSpaceId teamSpaceId) =>
        [.. documents.Select(Load).OfType<Loaded>()
            .Where(loaded => loaded.Proposal.BelongsTo(teamSpaceId))
            .OrderBy(loaded => loaded.SubmittedAt)
            .ThenBy(loaded => loaded.Name, StringComparer.Ordinal)
            .Select(loaded => loaded.Proposal)];

    public async ValueTask<IReadOnlyList<Domain.Proposal.Proposal>> AllInAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(teamSpaceId);
        await using var connection = await database.OpenAsync(cancellationToken).ConfigureAwait(false);
        var documents = await SqliteStateDatabase.RowsAsync(connection, null, AllInQuery, reader => reader.GetString(0), cancellationToken,
            ("@team", teamSpaceId.Value)).ConfigureAwait(false);
        return Ordered(documents, teamSpaceId);
    }

    /// <summary>The team spaces keeping proposals, in ordinal order.</summary>
    public IReadOnlyList<TeamSpaceId> TeamSpaces()
    {
        using var connection = database.Open();
        return [.. connection.Query<string>("SELECT DISTINCT team_space FROM proposals ORDER BY team_space").Select(name => new TeamSpaceId(name))];
    }

    /// <summary>
    /// Deletes the rows of the proposals of that team space first submitted strictly before <paramref name="oldestKept"/>;
    /// one submitted exactly then is kept.
    /// </summary>
    public void ForgetSubmittedBefore(TeamSpaceId teamSpaceId, DateTimeOffset oldestKept)
    {
        ArgumentNullException.ThrowIfNull(teamSpaceId);
        using var connection = database.Open();
        connection.Execute("DELETE FROM proposals WHERE team_space = @team AND submitted_at < @oldest",
            new { team = teamSpaceId.Value, oldest = oldestKept.UtcTicks });
    }

    public async ValueTask<IReadOnlyList<TeamSpaceId>> TeamSpacesAsync(CancellationToken cancellationToken)
    {
        await using var connection = await database.OpenAsync(cancellationToken).ConfigureAwait(false);
        var names = await SqliteStateDatabase.RowsAsync(connection, null, "SELECT DISTINCT team_space FROM proposals ORDER BY team_space",
            reader => reader.GetString(0), cancellationToken).ConfigureAwait(false);
        return [.. names.Select(name => new TeamSpaceId(name))];
    }

    public async ValueTask ForgetSubmittedBeforeAsync(TeamSpaceId teamSpaceId, DateTimeOffset oldestKept, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(teamSpaceId);
        await using var connection = await database.OpenAsync(cancellationToken).ConfigureAwait(false);
        await SqliteStateDatabase.ExecuteAsync(connection, "DELETE FROM proposals WHERE team_space = @team AND submitted_at < @oldest",
            cancellationToken, ("@team", teamSpaceId.Value), ("@oldest", oldestKept.UtcTicks)).ConfigureAwait(false);
    }

    private Loaded? Load(string? document)
    {
        var stored = document is null ? null : Parsed(document);
        if (stored is null)
        {
            return null;
        }

        try
        {
            var proposal = stored.Proposal();
            LoadedFrom.AddOrUpdate(proposal, Digest(document!));
            return new Loaded(proposal, stored.Submitted(), Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(stored.Id))));
        }
        catch (Exception unreadable) when (!StoreFiles.IsFatal(unreadable))
        {
            // Stryker disable once String : log text; the call itself is the tested "skipped and told" contract
            skipped(Printable.Of("Skipped an unreadable proposal of the database: " + unreadable.Message));
            return null;
        }
    }

    private StoredProposal? Parsed(string document)
    {
        try
        {
            var stored = JsonSerializer.Deserialize(document, StoredProposalJson.Documents.StoredProposal);
            _ = stored?.Submitted();
            return stored;
        }
        catch (Exception unreadable) when (!StoreFiles.IsFatal(unreadable))
        {
            // Stryker disable once String : log text; the call itself is the tested "skipped and told" contract
            skipped(Printable.Of("Skipped an unreadable proposal of the database: " + unreadable.Message));
            return null;
        }
    }

    private static string Digest(string document) => Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(document)));

    /// <summary>A proposal read, when it was first submitted and the name the file mode gives its document.</summary>
    private sealed record Loaded(Domain.Proposal.Proposal Proposal, DateTimeOffset SubmittedAt, string Name);
}
