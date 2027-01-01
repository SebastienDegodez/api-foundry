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
/// As in the file mode (<see cref="ProposalDocuments"/>), a <see cref="SaveAsync"/>, in one transaction that holds the
/// database's write lock, refuses a proposal whose row changed or disappeared since it was loaded, and keeps the first
/// submission time of a proposal saved again.
/// </para>
/// <see cref="ForgetSubmittedBeforeAsync"/> deletes the rows of the proposals first submitted before a time (the same retention
/// as the file mode, PRD §11 Données, H3, decision Q2 of #617), and those of their automatic merges.
/// </summary>
internal sealed class SqliteProposalStore : IProposalRepository, IKeptProposalsGateway
{
    private const string DocumentQuery = "SELECT document FROM proposals WHERE team_space = @team AND id = @id";

    private const string AllInQuery = "SELECT document FROM proposals WHERE team_space = @team";

    private readonly SqliteStateDatabase database;
    private readonly ProposalDocuments documents;

    /// <param name="database">The database of the instance's state.</param>
    /// <param name="time">The clock stamping the first save of a proposal.</param>
    /// <param name="skipped">Told why a document was skipped; a warning on the standard error by default.</param>
    public SqliteProposalStore(SqliteStateDatabase database, TimeProvider? time = null, Action<string>? skipped = null)
    {
        this.database = database ?? throw new ArgumentNullException(nameof(database));
        documents = new ProposalDocuments(time ?? TimeProvider.System, skipped ?? StoreFiles.Warn);
    }

    public async ValueTask<Domain.Proposal.Proposal?> FindAsync(ProposalId id, TeamSpaceId teamSpaceId, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(id);
        ArgumentNullException.ThrowIfNull(teamSpaceId);
        await using var connection = await database.OpenAsync(cancellationToken).ConfigureAwait(false);
        var kept = await SqliteStateDatabase.RowsAsync(connection, null, DocumentQuery, reader => reader.GetString(0), cancellationToken,
            ("@team", teamSpaceId.Value), ("@id", id.Value)).ConfigureAwait(false);
        return documents.Found(kept.SingleOrDefault(), id, teamSpaceId);
    }

    public async ValueTask SaveAsync(Domain.Proposal.Proposal proposal, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(proposal);
        var stored = StoredProposal.Of(proposal, DateTimeOffset.UnixEpoch);
        await using var connection = await database.OpenAsync(cancellationToken).ConfigureAwait(false);
        await using var transaction = (SqliteTransaction)await connection.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);
        var current = (await SqliteStateDatabase.RowsAsync(connection, transaction, DocumentQuery, reader => reader.GetString(0), cancellationToken,
            ("@team", stored.TeamSpace), ("@id", stored.Id)).ConfigureAwait(false)).SingleOrDefault();
        var (submittedAt, document) = documents.WrittenOverUnchanged(proposal, stored, current);
        await SqliteStateDatabase.WriteAsync(transaction, WriteQuery(current), cancellationToken, ("@team", stored.TeamSpace), ("@id", stored.Id),
            ("@submitted", submittedAt.UtcTicks), ("@document", document)).ConfigureAwait(false);

        await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
        ProposalDocuments.Kept(proposal, document);
    }

    private static string WriteQuery(string? current) => current is null
        ? "INSERT INTO proposals (team_space, id, submitted_at, document) VALUES (@team, @id, @submitted, @document)"
        : "UPDATE proposals SET submitted_at = @submitted, document = @document WHERE team_space = @team AND id = @id";

    public async ValueTask RemoveAsync(ProposalId id, TeamSpaceId teamSpaceId, CancellationToken cancellationToken)
    {
        await using var connection = await database.OpenAsync(cancellationToken).ConfigureAwait(false);
        await SqliteStateDatabase.ExecuteAsync(connection, "DELETE FROM proposals WHERE team_space = @team AND id = @id",
            cancellationToken, ("@team", teamSpaceId.Value), ("@id", id.Value)).ConfigureAwait(false);
    }

    public async ValueTask<IReadOnlyList<Domain.Proposal.Proposal>> AllInAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(teamSpaceId);
        await using var connection = await database.OpenAsync(cancellationToken).ConfigureAwait(false);
        var kept = await SqliteStateDatabase.RowsAsync(connection, null, AllInQuery, reader => reader.GetString(0), cancellationToken,
            ("@team", teamSpaceId.Value)).ConfigureAwait(false);
        return documents.Ordered(kept, teamSpaceId);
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
        await SqliteStateDatabase.ExecuteAsync(connection, DatabaseAutomaticMerges.ForgetOrphans, cancellationToken, ("@team", teamSpaceId.Value)).ConfigureAwait(false);
    }
}
