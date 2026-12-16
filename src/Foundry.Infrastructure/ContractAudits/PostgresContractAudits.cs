using Foundry.Application.ContractAudits;
using Foundry.Domain.Contract;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Stores;

namespace Foundry.Infrastructure.ContractAudits;

/// <summary>
/// The last audit of each contract of every team space, and the repository its git audits were read from, in the
/// PostgreSQL database of the instance (E1.9, PRD of the portal §12), shared by every replica: one row of
/// <c>contract_audits</c> per team space, holding the very JSON document the file mode writes (<see cref="FileContractAudits"/>)
/// as <c>text</c>, so that the three modes read the same. Each change reads the document and writes the next one in one
/// transaction that first takes the lock of the audits of the team space (design D4), with the same rule as the file mode:
/// no change is lost when two replicas audit at once, and a reader sees the former or the next document whole. A document
/// it cannot read (written by a later version) counts as no audit and is reported to <c>skipped</c>: the next audit writes
/// it again. A team space reads only its own document (§11 Isolation).
/// </summary>
internal sealed class PostgresContractAudits : IContractAuditsGateway
{
    private const string DocumentQuery = "SELECT document FROM contract_audits WHERE team_space = @team";

    private const string ReplaceQuery =
        "INSERT INTO contract_audits (team_space, document) VALUES (@team, @document) ON CONFLICT (team_space) DO UPDATE SET document = excluded.document";

    private readonly PostgresStateDatabase database;
    private readonly Action<string> skipped;

    /// <param name="database">The database of the instance's state.</param>
    /// <param name="skipped">Told why a document was ignored; a warning on the standard error by default.</param>
    public PostgresContractAudits(PostgresStateDatabase database, Action<string>? skipped = null)
    {
        this.database = database ?? throw new ArgumentNullException(nameof(database));
        this.skipped = skipped ?? StoreFiles.Warn;
    }

    public async ValueTask ReplaceAsync(
        TeamSpaceId teamSpaceId, SourceKind source, RepositoryName? readFrom, IReadOnlyList<ContractAudited> audited, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(teamSpaceId);
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(audited);
        await using var connection = await database.OpenAsync(cancellationToken).ConfigureAwait(false);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);
        await PostgresStateDatabase.LockAsync(transaction, PostgresLockKinds.ContractAudits, teamSpaceId.Value, cancellationToken).ConfigureAwait(false);
        var current = (await PostgresStateDatabase.RowsAsync(connection, transaction, DocumentQuery, reader => reader.GetString(0), cancellationToken,
            ("@team", teamSpaceId.Value)).ConfigureAwait(false)).SingleOrDefault();
        var next = FileContractAudits.Replaced(Read(current), source, readFrom, audited);
        await PostgresStateDatabase.ExecuteInTransactionAsync(transaction, ReplaceQuery, cancellationToken,
            ("@team", teamSpaceId.Value), ("@document", StoredAudits.TextOf(next))).ConfigureAwait(false);
        await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
    }

    public async ValueTask<AuditsKept> KeptAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(teamSpaceId);
        await using var connection = await database.OpenAsync(cancellationToken).ConfigureAwait(false);
        var document = (await PostgresStateDatabase.RowsAsync(connection, null, DocumentQuery, reader => reader.GetString(0), cancellationToken,
            ("@team", teamSpaceId.Value)).ConfigureAwait(false)).SingleOrDefault();
        return Read(document);
    }

    /// <summary>The audits a document keeps; none without one, or when it cannot be read.</summary>
    private AuditsKept Read(string? document) =>
        (document is null ? null : StoredRows.ReadOrSkip(document, StoredAudits.KeptOf, skipped, "Ignored the unreadable audits of the database: "))
        ?? StoredAudits.None;
}
