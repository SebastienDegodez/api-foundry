using Foundry.Application.Proposal;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Stores;

namespace Foundry.Infrastructure.Proposal;

/// <summary>
/// The last reading of Microcks of every team space in the PostgreSQL database of the instance (FR-104, NFR-03, PRD of the
/// portal §12), shared by every replica: one row of <c>microcks_readings</c> per team space, holding the very JSON document
/// the file mode writes (<see cref="FileMicrocksReadings"/>) as <c>text</c>, replaced at each reading in one statement, so
/// that a reader on any replica sees the former or the next one whole. A document it cannot read (written by a later
/// version) counts as no reading and is reported to <c>skipped</c>: the next pass writes it again. Names and dates only,
/// never a value of an example (NFR-02). A team space reads only its own (§11 Isolation).
/// </summary>
internal sealed class PostgresMicrocksReadings : IMicrocksReadingStoreGateway
{
    private const string WriteQuery = "INSERT INTO microcks_readings (team_space, document) VALUES (@team, @document) "
        + "ON CONFLICT (team_space) DO UPDATE SET document = excluded.document";

    private const string ReadQuery = "SELECT document FROM microcks_readings WHERE team_space = @team";

    private readonly PostgresStateDatabase database;
    private readonly Action<string> skipped;

    /// <param name="database">The database of the instance's state.</param>
    /// <param name="skipped">Told why a document was ignored; a warning on the standard error by default.</param>
    public PostgresMicrocksReadings(PostgresStateDatabase database, Action<string>? skipped = null)
    {
        this.database = database ?? throw new ArgumentNullException(nameof(database));
        this.skipped = skipped ?? StoreFiles.Warn;
    }

    public async ValueTask WriteAsync(TeamSpaceId teamSpaceId, MicrocksReading reading, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(teamSpaceId);
        ArgumentNullException.ThrowIfNull(reading);
        await using var connection = await database.OpenAsync(cancellationToken).ConfigureAwait(false);
        await PostgresStateDatabase.ExecuteAsync(connection, WriteQuery, cancellationToken,
            ("@team", teamSpaceId.Value), ("@document", StoredReading.TextOf(reading))).ConfigureAwait(false);
    }

    public async ValueTask<MicrocksReading?> ReadAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(teamSpaceId);
        await using var connection = await database.OpenAsync(cancellationToken).ConfigureAwait(false);
        var documents = await PostgresStateDatabase.RowsAsync(connection, null, ReadQuery, reader => reader.GetString(0), cancellationToken,
            ("@team", teamSpaceId.Value)).ConfigureAwait(false);
        return documents.SingleOrDefault() is { } document
            ? StoredRows.ReadOrSkip(document, StoredReading.ReadingOf, skipped, "Ignored the unreadable reading of Microcks of the database: ")
            : null;
    }
}
