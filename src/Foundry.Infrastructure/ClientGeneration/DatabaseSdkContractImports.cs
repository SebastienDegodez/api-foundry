using Foundry.Application.ClientGeneration;
using Foundry.Domain.ClientGeneration;
using Foundry.Infrastructure.Stores;

namespace Foundry.Infrastructure.ClientGeneration;

/// <summary>
/// The contracts Foundry imported for the SDK repositories in the database of the instance's state, SQLite or PostgreSQL
/// (EP-007): one row of <c>sdk_contracts</c> per import, in the order they were recorded, holding the very JSON line the file mode
/// appends (<see cref="FileSdkContractImports"/>); an import of an identifier already recorded is never kept twice, nor
/// rewritten.
/// </summary>
internal sealed class DatabaseSdkContractImports(IStateDatabase database, TimeProvider clock, Action<string>? skipped = null) : ISdkContractImportJournalGateway
{
    private const string Insert = "INSERT INTO sdk_contracts (id, api, language, line) VALUES (@id, @api, @language, @line) ON CONFLICT (id) DO NOTHING";
    private const string Select = "SELECT line FROM sdk_contracts ORDER BY position";

    private readonly Action<string> skipped = skipped ?? StoreFiles.Warn;

    public async Task<SdkContractImports> ReadAsync(CancellationToken cancellationToken)
    {
        await using var connection = await database.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        return SdkContractLines.ImportsOf(await StateCommands.TextsAsync(connection, null, Select, cancellationToken).ConfigureAwait(false), skipped);
    }

    public async Task RecordAsync(SdkContractImportId id, SdkContractImported imported, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(id);
        ArgumentNullException.ThrowIfNull(imported);
        await using var connection = await database.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await StateCommands.ExecuteAsync(connection, null, Insert, cancellationToken,
            ("@id", id.Text), ("@api", imported.Target.Api.Value), ("@language", imported.Target.Language.Value),
            ("@line", SdkContractLines.LineOf(id, imported, clock.GetUtcNow()))).ConfigureAwait(false);
    }
}
