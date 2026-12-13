using System.Text.Json;
using Dapper;
using Foundry.Application.Catalogue;
using Foundry.Domain.Catalogue;
using Foundry.Infrastructure.Stores;

namespace Foundry.Infrastructure.Catalogue;

/// <summary>
/// The catalogue in the SQLite database of the instance (FR-101, PRD of the portal §12): the one row of <c>catalogue</c>,
/// holding the very JSON document the file mode writes (<see cref="FileCatalogueStore"/>), so that both modes read the
/// same; each pass replaces it whole and raises its generation. The document read stays in memory with its generation, so
/// that a reading of 500 APIs answers under 300 ms at the 95th percentile (NFR-03): a reading asks only the generation and
/// reads the document again once it changed, one reading at a time for all the readings waiting on it. A document it
/// cannot read (written by a later version) counts as no catalogue, is never kept and is reported to <c>skipped</c>: the
/// next pass writes it again.
/// </summary>
public sealed class SqliteCatalogueStore : ICatalogueStoreGateway
{
    private const string GenerationQuery = "SELECT generation FROM catalogue WHERE id = 1";

    private readonly SqliteStateDatabase database;
    private readonly Action<string> skipped;
    private readonly Lock reading = new();
    private volatile KeptCatalogue? kept;

    /// <param name="database">The database of the instance's state.</param>
    /// <param name="skipped">Told why a document was ignored; a warning on the standard error by default.</param>
    public SqliteCatalogueStore(SqliteStateDatabase database, Action<string>? skipped = null)
    {
        this.database = database ?? throw new ArgumentNullException(nameof(database));
        this.skipped = skipped ?? StoreFiles.Warn;
    }

    public void Write(InternalCatalogue catalogue)
    {
        ArgumentNullException.ThrowIfNull(catalogue);
        var written = JsonSerializer.Serialize(StoredCatalogue.Of(catalogue), StoredCatalogueJson.Default.StoredCatalogue);
        using var connection = database.Open();
        using var transaction = connection.BeginTransaction();
        SqliteStateDatabase.Write(transaction,
            "INSERT INTO catalogue (id, generation, document) VALUES (1, 1, @document) "
            + "ON CONFLICT (id) DO UPDATE SET generation = generation + 1, document = excluded.document",
            ("@document", written));
        transaction.Commit();
    }

    public InternalCatalogue? Read()
    {
        using var connection = database.Open();
        if (connection.QuerySingleOrDefault<long?>(GenerationQuery) is not { } generation)
        {
            return null;
        }

        return KeptAt(generation) ?? ReadAgain();
    }

    /// <summary>The copy in memory while it is that generation; none otherwise.</summary>
    private InternalCatalogue? KeptAt(long generation) => kept is { } known && known.Generation == generation ? known.Catalogue : null;

    /// <summary>Reads the row once for the readings waiting on it, and keeps what it read when it could read it.</summary>
    private InternalCatalogue? ReadAgain()
    {
        lock (reading)
        {
            using var connection = database.Open();
            var row = connection.QuerySingleOrDefault<CatalogueRow>("SELECT generation AS Generation, document AS Document FROM catalogue WHERE id = 1");
            if (row is null)
            {
                return null;
            }

            if (KeptAt(row.Generation) is { } known)
            {
                return known;
            }

            var catalogue = Parsed(row.Document);
            kept = catalogue is null ? null : new KeptCatalogue(row.Generation, catalogue);
            return catalogue;
        }
    }

    private InternalCatalogue? Parsed(string document)
    {
        try
        {
            return JsonSerializer.Deserialize(document, StoredCatalogueJson.Default.StoredCatalogue)?.Catalogue();
        }
        catch (Exception unreadable) when (!StoreFiles.IsFatal(unreadable))
        {
            // Stryker disable once String : log text; the call itself is the tested "skipped and told" contract
            skipped("Ignored the unreadable catalogue of the database: " + unreadable.Message);
            return null;
        }
    }

    /// <summary>The catalogue read and the generation of its row.</summary>
    private sealed record KeptCatalogue(long Generation, InternalCatalogue Catalogue);

    /// <summary>The row of the catalogue, as Dapper.AOT maps it at build time.</summary>
    internal sealed class CatalogueRow
    {
        public long Generation { get; set; }

        public string Document { get; set; } = "";
    }
}
