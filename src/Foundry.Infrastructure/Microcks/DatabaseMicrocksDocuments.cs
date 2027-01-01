using Foundry.Infrastructure.Stores;

namespace Foundry.Infrastructure.Microcks;

/// <summary>
/// The last reading of Microcks in the database of the instance's state, SQLite or PostgreSQL: one row of
/// <c>microcks_last_reading</c> per document, the very one the file mode writes (<see cref="FileMicrocksDocuments"/>).
/// </summary>
internal sealed class DatabaseMicrocksDocuments(IStateDatabase database) : IMicrocksDocuments
{
    private const string Select = "SELECT document FROM microcks_last_reading WHERE id = @id";
    private const string SelectIds = "SELECT id FROM microcks_last_reading";
    private const string Upsert = "INSERT INTO microcks_last_reading (id, document) VALUES (@id, @document) ON CONFLICT (id) DO UPDATE SET document = excluded.document";
    private const string Delete = "DELETE FROM microcks_last_reading WHERE id = @id";

    public async Task<string?> ReadAsync(string id, CancellationToken cancellationToken)
    {
        await using var connection = await database.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        return (await StateCommands.TextsAsync(connection, null, Select, cancellationToken, ("@id", id)).ConfigureAwait(false)).SingleOrDefault();
    }

    public async Task WriteAsync(string id, string document, CancellationToken cancellationToken)
    {
        await using var connection = await database.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await StateCommands.ExecuteAsync(connection, null, Upsert, cancellationToken, ("@id", id), ("@document", document)).ConfigureAwait(false);
    }

    public async Task KeepOnlyAsync(IReadOnlySet<string> ids, CancellationToken cancellationToken)
    {
        await using var connection = await database.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        foreach (var gone in (await StateCommands.TextsAsync(connection, null, SelectIds, cancellationToken).ConfigureAwait(false)).Where(id => !ids.Contains(id)))
        {
            await StateCommands.ExecuteAsync(connection, null, Delete, cancellationToken, ("@id", gone)).ConfigureAwait(false);
        }
    }
}
