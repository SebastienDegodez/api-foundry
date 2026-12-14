using System.Text;
using System.Text.Json;
using Dapper;
using Foundry.Application.Design;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Stores;
using Microsoft.Data.Sqlite;

namespace Foundry.Infrastructure.Design;

/// <summary>
/// The AI outputs of every team space in the SQLite database of the instance (E1.7, PRD §11 Scalability, PRD of the portal
/// §12): one row of <c>ai_outputs</c> per team space, provider and API version, holding the very JSON document the file
/// mode writes (<see cref="FileAiOutputs"/>). A change reads the current document again and replaces it in one transaction
/// that holds the database's write lock: two generations never lose each other's outputs, and a reader sees the former or
/// the next document whole. A next document beyond <see cref="FileAiOutputs.LargestDocument"/> bytes is not kept, reported
/// to <c>skipped</c>: the AI is asked again. A document it cannot read, or written for another provider, API or version,
/// counts as no output, reported to <c>skipped</c>: the next output replaces it. A database that cannot be read is no output
/// from <see cref="Written"/> and an error from <see cref="Update"/>. A team space reads only its own documents (§11 Isolation).
/// </summary>
public sealed class SqliteAiOutputs : IAiOutputsGateway
{
    private const string DocumentQuery =
        "SELECT document FROM ai_outputs WHERE team_space = @team AND provider = @provider AND api = @api AND version = @version";

    private const string Upsert =
        "INSERT INTO ai_outputs (team_space, provider, api, version, document) VALUES (@team, @provider, @api, @version, @document) "
        + "ON CONFLICT (team_space, provider, api, version) DO UPDATE SET document = excluded.document";

    private readonly SqliteStateDatabase database;
    private readonly Action<string> skipped;

    /// <param name="database">The database of the instance's state.</param>
    /// <param name="skipped">Told why a document counts as no output; a warning on the standard error by default.</param>
    public SqliteAiOutputs(SqliteStateDatabase database, Action<string>? skipped = null)
    {
        this.database = database ?? throw new ArgumentNullException(nameof(database));
        this.skipped = skipped ?? StoreFiles.Warn;
    }

    public WrittenAiOutputs Written(TeamSpaceId teamSpaceId, AiProvider provider, ApiIdentity api)
    {
        ArgumentNullException.ThrowIfNull(teamSpaceId);
        ArgumentNullException.ThrowIfNull(provider);
        ArgumentNullException.ThrowIfNull(api);
        try
        {
            using var connection = database.Open();
            return Read(connection.QuerySingleOrDefault<string>(DocumentQuery, new { team = teamSpaceId.Value, provider = provider.Identifier, api = api.Name.Value, version = api.Version.Value }), provider, api);
        }
        catch (SqliteException unreadable)
        {
            // Stryker disable once String : log text; no output is the tested contract
            skipped("Cannot read the AI outputs of " + teamSpaceId.Value + " in the database: " + unreadable.GetType().Name);
            return WrittenAiOutputs.None();
        }
    }

    public void Update(TeamSpaceId teamSpaceId, AiProvider provider, ApiIdentity api, Func<WrittenAiOutputs, WrittenAiOutputs> change)
    {
        ArgumentNullException.ThrowIfNull(teamSpaceId);
        ArgumentNullException.ThrowIfNull(provider);
        ArgumentNullException.ThrowIfNull(api);
        ArgumentNullException.ThrowIfNull(change);
        using var connection = database.Open();
        using var transaction = connection.BeginTransaction();
        var current = Read(connection.QuerySingleOrDefault<string>(DocumentQuery, new { team = teamSpaceId.Value, provider = provider.Identifier, api = api.Name.Value, version = api.Version.Value }, transaction), provider, api);
        if (Next(teamSpaceId, provider, api, change(current)) is not { } next)
        {
            return;
        }

        SqliteStateDatabase.Write(transaction, Upsert,
            ("@team", teamSpaceId.Value), ("@provider", provider.Identifier), ("@api", api.Name.Value), ("@version", api.Version.Value), ("@document", next));
        transaction.Commit();
    }

    /// <summary>The async twin of <see cref="Written"/>: the same row, read through the ADO.NET asynchronous API.</summary>
    public async ValueTask<WrittenAiOutputs> WrittenAsync(TeamSpaceId teamSpaceId, AiProvider provider, ApiIdentity api, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(teamSpaceId);
        ArgumentNullException.ThrowIfNull(provider);
        ArgumentNullException.ThrowIfNull(api);
        try
        {
            await using var connection = await database.OpenAsync(cancellationToken).ConfigureAwait(false);
            return Read(await DocumentAsync(connection, null, teamSpaceId, provider, api, cancellationToken).ConfigureAwait(false), provider, api);
        }
        catch (SqliteException unreadable)
        {
            // Stryker disable once String : log text; no output is the tested contract
            skipped("Cannot read the AI outputs of " + teamSpaceId.Value + " in the database: " + unreadable.GetType().Name);
            return WrittenAiOutputs.None();
        }
    }

    /// <summary>
    /// The async twin of <see cref="Update"/>: the same read, change and replacement in one transaction, through the ADO.NET
    /// asynchronous API (Dapper.AOT does not take a command definition with a token).
    /// </summary>
    public async ValueTask UpdateAsync(TeamSpaceId teamSpaceId, AiProvider provider, ApiIdentity api, Func<WrittenAiOutputs, WrittenAiOutputs> change, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(teamSpaceId);
        ArgumentNullException.ThrowIfNull(provider);
        ArgumentNullException.ThrowIfNull(api);
        ArgumentNullException.ThrowIfNull(change);
        await using var connection = await database.OpenAsync(cancellationToken).ConfigureAwait(false);
        await using var transaction = (SqliteTransaction)await connection.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);
        var current = Read(await DocumentAsync(connection, transaction, teamSpaceId, provider, api, cancellationToken).ConfigureAwait(false), provider, api);
        if (Next(teamSpaceId, provider, api, change(current)) is not { } next)
        {
            return;
        }

        await SqliteStateDatabase.WriteAsync(transaction, Upsert, cancellationToken,
            ("@team", teamSpaceId.Value), ("@provider", provider.Identifier), ("@api", api.Name.Value), ("@version", api.Version.Value), ("@document", next)).ConfigureAwait(false);
        await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
    }

    private static async Task<string?> DocumentAsync(SqliteConnection connection, SqliteTransaction? transaction, TeamSpaceId teamSpaceId, AiProvider provider, ApiIdentity api, CancellationToken cancellationToken)
    {
        await using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = DocumentQuery;
        command.Parameters.AddWithValue("@team", teamSpaceId.Value);
        command.Parameters.AddWithValue("@provider", provider.Identifier);
        command.Parameters.AddWithValue("@api", api.Name.Value);
        command.Parameters.AddWithValue("@version", api.Version.Value);
        return await command.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false) as string;
    }

    /// <summary>The next document, serialized; none, and told, when it is beyond the largest document kept.</summary>
    private string? Next(TeamSpaceId teamSpaceId, AiProvider provider, ApiIdentity api, WrittenAiOutputs outputs)
    {
        var next = JsonSerializer.Serialize(AiOutputsDocument.Of(provider, api, outputs), AiOutputsJson.Default.AiOutputsDocument);
        if (Encoding.UTF8.GetByteCount(next) <= FileAiOutputs.LargestDocument)
        {
            return next;
        }

        // Stryker disable once String : log text; outputs not kept are the tested contract
        skipped("Did not keep the AI outputs of " + teamSpaceId.Value + ": they are larger than " + FileAiOutputs.LargestDocument + " bytes");
        return null;
    }

    private WrittenAiOutputs Read(string? document, AiProvider provider, ApiIdentity api)
    {
        if (document is null)
        {
            return WrittenAiOutputs.None();
        }

        try
        {
            var read = JsonSerializer.Deserialize(document, AiOutputsJson.Default.AiOutputsDocument);
            if (read is null || !read.IsFor(provider, api))
            {
                // Stryker disable once String : log text; no output is the tested contract
                skipped("Ignored AI outputs of the database written for another provider, API or version");
                return WrittenAiOutputs.None();
            }

            return read.Outputs();
        }
        catch (Exception unreadable) when (unreadable is JsonException or ArgumentException or FormatException or InvalidOperationException)
        {
            // Stryker disable once String : log text; no output is the tested contract
            skipped("Ignored unreadable AI outputs of the database: " + unreadable.GetType().Name);
            return WrittenAiOutputs.None();
        }
    }
}
