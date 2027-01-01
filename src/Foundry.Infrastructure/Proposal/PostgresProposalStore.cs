using Foundry.Application.Proposal;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Stores;

namespace Foundry.Infrastructure.Proposal;

/// <summary>
/// The proposals of every team space in the PostgreSQL database of the instance (EP-008-S06, PRD of the portal §12), shared
/// by every replica: one row of <c>proposals</c> each, holding the very JSON document the file mode writes
/// (<see cref="FileProposalStore"/>) as <c>text</c>, never <c>jsonb</c>, which would rewrite it, with the time it was first
/// saved, so that the three modes read the same.
/// <para>
/// As in the file mode (<see cref="ProposalDocuments"/>), a <see cref="SaveAsync"/> refuses a proposal whose row changed or
/// disappeared since it was loaded, and keeps the first submission time of a proposal saved again: its transaction first
/// takes the lock of the proposals of the team space (design D4), so that two replicas saving the same proposal never both
/// write over the row they read.
/// </para>
/// <see cref="ForgetSubmittedBeforeAsync"/> deletes the rows of the proposals first submitted before a time (the same retention
/// as the file mode, PRD §11 Données, H3, decision Q2 of #617), and those of their automatic merges.
/// </summary>
internal sealed class PostgresProposalStore : IProposalRepository, IKeptProposalsGateway
{
    private const string DocumentQuery = "SELECT document FROM proposals WHERE team_space = @team AND id = @id";

    private const string AllInQuery = "SELECT document FROM proposals WHERE team_space = @team";

    private readonly PostgresStateDatabase database;
    private readonly ProposalDocuments documents;

    /// <param name="database">The database of the instance's state.</param>
    /// <param name="time">The clock stamping the first save of a proposal.</param>
    /// <param name="skipped">Told why a document was skipped; a warning on the standard error by default.</param>
    public PostgresProposalStore(PostgresStateDatabase database, TimeProvider? time = null, Action<string>? skipped = null)
    {
        this.database = database ?? throw new ArgumentNullException(nameof(database));
        documents = new ProposalDocuments(time ?? TimeProvider.System, skipped ?? StoreFiles.Warn);
    }

    public async ValueTask<Domain.Proposal.Proposal?> FindAsync(ProposalId id, TeamSpaceId teamSpaceId, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(id);
        ArgumentNullException.ThrowIfNull(teamSpaceId);
        await using var connection = await database.OpenAsync(cancellationToken).ConfigureAwait(false);
        var kept = await PostgresStateDatabase.RowsAsync(connection, null, DocumentQuery, reader => reader.GetString(0), cancellationToken,
            ("@team", teamSpaceId.Value), ("@id", id.Value)).ConfigureAwait(false);
        return documents.Found(kept.SingleOrDefault(), id, teamSpaceId);
    }

    public async ValueTask SaveAsync(Domain.Proposal.Proposal proposal, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(proposal);
        var stored = StoredProposal.Of(proposal, DateTimeOffset.UnixEpoch);
        await using var connection = await database.OpenAsync(cancellationToken).ConfigureAwait(false);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);
        await PostgresStateDatabase.LockAsync(transaction, PostgresLockKinds.Proposals, stored.TeamSpace, cancellationToken).ConfigureAwait(false);
        var current = (await PostgresStateDatabase.RowsAsync(connection, transaction, DocumentQuery, reader => reader.GetString(0), cancellationToken,
            ("@team", stored.TeamSpace), ("@id", stored.Id)).ConfigureAwait(false)).SingleOrDefault();
        var (submittedAt, document) = documents.WrittenOverUnchanged(proposal, stored, current);
        await PostgresStateDatabase.ExecuteInTransactionAsync(transaction, WriteQuery(current), cancellationToken, ("@team", stored.TeamSpace), ("@id", stored.Id),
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
        await PostgresStateDatabase.ExecuteAsync(connection, "DELETE FROM proposals WHERE team_space = @team AND id = @id",
            cancellationToken, ("@team", teamSpaceId.Value), ("@id", id.Value)).ConfigureAwait(false);
    }

    public async ValueTask<IReadOnlyList<Domain.Proposal.Proposal>> AllInAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(teamSpaceId);
        await using var connection = await database.OpenAsync(cancellationToken).ConfigureAwait(false);
        var kept = await PostgresStateDatabase.RowsAsync(connection, null, AllInQuery, reader => reader.GetString(0), cancellationToken,
            ("@team", teamSpaceId.Value)).ConfigureAwait(false);
        return documents.Ordered(kept, teamSpaceId);
    }

    public async ValueTask<IReadOnlyList<TeamSpaceId>> TeamSpacesAsync(CancellationToken cancellationToken)
    {
        await using var connection = await database.OpenAsync(cancellationToken).ConfigureAwait(false);
        var names = await PostgresStateDatabase.RowsAsync(connection, null, "SELECT team_space FROM proposals GROUP BY team_space ORDER BY team_space COLLATE \"C\"",
            reader => reader.GetString(0), cancellationToken).ConfigureAwait(false);
        return [.. names.Select(name => new TeamSpaceId(name))];
    }

    public async ValueTask ForgetSubmittedBeforeAsync(TeamSpaceId teamSpaceId, DateTimeOffset oldestKept, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(teamSpaceId);
        await using var connection = await database.OpenAsync(cancellationToken).ConfigureAwait(false);
        await PostgresStateDatabase.ExecuteAsync(connection, "DELETE FROM proposals WHERE team_space = @team AND submitted_at < @oldest",
            cancellationToken, ("@team", teamSpaceId.Value), ("@oldest", oldestKept.UtcTicks)).ConfigureAwait(false);
        await PostgresStateDatabase.ExecuteAsync(connection, DatabaseAutomaticMerges.ForgetOrphans, cancellationToken, ("@team", teamSpaceId.Value)).ConfigureAwait(false);
    }
}
