using Foundry.Application.Catalogue;
using Foundry.Domain.Catalogue;
using Foundry.Infrastructure.Stores;

namespace Foundry.Infrastructure.Catalogue;

/// <summary>
/// The internal view of the catalogue in the PostgreSQL database of the instance (FR-101, PRD of the portal §12), shared by
/// every replica: the one row of <c>catalogue</c>, holding the very JSON document the file mode writes
/// (<see cref="FileCatalogueStore"/>) as <c>text</c>, replaced by each pass of the projection in one statement that raises
/// its generation. Each replica keeps the catalogue it read in memory while the generation holds, and reads the row again
/// once a pass of any replica raised it: the three replicas serve the same catalogue (#618 AC-02). A document it cannot read
/// (written by a later version) counts as no catalogue and is reported to <c>skipped</c>: the next pass writes it again.
/// </summary>
internal sealed class PostgresCatalogueStore : ICatalogueStoreGateway, IDisposable
{
    private const string WriteQuery =
        "INSERT INTO catalogue (id, generation, document) VALUES (1, 1, @document) "
        + "ON CONFLICT (id) DO UPDATE SET generation = catalogue.generation + 1, document = excluded.document";

    private const string GenerationQuery = "SELECT generation FROM catalogue WHERE id = 1";
    private const string RowQuery = "SELECT generation, document FROM catalogue WHERE id = 1";

    private readonly PostgresStateDatabase database;
    private readonly Action<string> skipped;

    // The readings of this replica wait on one gate: a lock cannot be held across an await.
    private readonly SemaphoreSlim reading = new(1, 1);
    private volatile KeptCatalogue? kept;

    /// <param name="database">The database of the instance's state.</param>
    /// <param name="skipped">Told why a document was ignored; a warning on the standard error by default.</param>
    public PostgresCatalogueStore(PostgresStateDatabase database, Action<string>? skipped = null)
    {
        this.database = database ?? throw new ArgumentNullException(nameof(database));
        this.skipped = skipped ?? StoreFiles.Warn;
    }

    public async Task WriteAsync(InternalCatalogue catalogue, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(catalogue);
        await using var connection = await database.OpenAsync(cancellationToken).ConfigureAwait(false);
        await PostgresStateDatabase.ExecuteAsync(connection, WriteQuery, cancellationToken, ("@document", StoredCatalogue.TextOf(catalogue))).ConfigureAwait(false);
    }

    /// <summary>The internal view of the last pass: the copy in memory while its generation holds, the row read again otherwise; none before the first pass.</summary>
    public async Task<InternalCatalogue?> ReadAsync(CancellationToken cancellationToken)
    {
        await using var connection = await database.OpenAsync(cancellationToken).ConfigureAwait(false);
        var generations = await PostgresStateDatabase.RowsAsync(connection, null, GenerationQuery, row => row.GetInt64(0), cancellationToken).ConfigureAwait(false);
        if (generations.Count == 0)
        {
            return null;
        }

        return KeptAt(generations[0]) ?? await ReadAgainAsync(cancellationToken).ConfigureAwait(false);
    }

    /// <summary>The copy in memory while it is that generation; none otherwise.</summary>
    private InternalCatalogue? KeptAt(long generation) => kept is { } known && known.Generation == generation ? known.Catalogue : null;

    /// <summary>Reads the row once for the readings waiting on it, then keeps what it read.</summary>
    private async Task<InternalCatalogue?> ReadAgainAsync(CancellationToken cancellationToken)
    {
        await reading.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            await using var connection = await database.OpenAsync(cancellationToken).ConfigureAwait(false);
            var rows = await PostgresStateDatabase.RowsAsync(connection, null, RowQuery, row => (Generation: row.GetInt64(0), Document: row.GetString(1)),
                cancellationToken).ConfigureAwait(false);
            if (rows.Count == 0)
            {
                return null;
            }

            var (generation, document) = rows[0];
            if (KeptAt(generation) is { } known)
            {
                return known;
            }

            var catalogue = StoredRows.ReadOrSkip(document, StoredCatalogue.CatalogueOf, skipped, "Ignored the unreadable catalogue of the database: ");
            kept = catalogue is null ? null : new KeptCatalogue(generation, catalogue);
            return catalogue;
        }
        finally
        {
            reading.Release();
        }
    }

    public void Dispose() => reading.Dispose();

    /// <summary>The catalogue read and the generation of its row.</summary>
    private sealed record KeptCatalogue(long Generation, InternalCatalogue Catalogue);
}
