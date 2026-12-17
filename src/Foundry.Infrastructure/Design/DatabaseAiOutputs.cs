using System.Data.Common;
using Foundry.Application.Design;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Stores;

namespace Foundry.Infrastructure.Design;

/// <summary>
/// The AI outputs of every team space in the database of the instance's state, SQLite or PostgreSQL (E1.7, PRD §11
/// Scalability, PRD of the portal §12, #617, #618): one row of <c>ai_outputs</c> per team space, provider and API version,
/// holding the very JSON document the file mode writes (<see cref="FileAiOutputs"/>). A change reads the current document
/// again and replaces it in one transaction that holds the AI outputs of its team space
/// (<see cref="IStateDatabase.HoldAsync"/>): two generations, on one replica or two, never lose each other's outputs, and a
/// reader sees the former or the next document whole. Bounded, read and skipped as in the file mode
/// (<see cref="StoredAiOutputs"/>). A database that cannot be read is no output from <see cref="WrittenAsync"/> and an error
/// from <see cref="UpdateAsync"/>. A team space reads only its own documents (§11 Isolation).
/// </summary>
internal sealed class DatabaseAiOutputs : IAiOutputsGateway
{
    private const string DocumentQuery =
        "SELECT document FROM ai_outputs WHERE team_space = @team AND provider = @provider AND api = @api AND version = @version";

    private const string Upsert =
        "INSERT INTO ai_outputs (team_space, provider, api, version, document) VALUES (@team, @provider, @api, @version, @document) "
        + "ON CONFLICT (team_space, provider, api, version) DO UPDATE SET document = excluded.document";

    private readonly IStateDatabase database;
    private readonly Action<string> skipped;

    /// <param name="database">The database of the instance's state.</param>
    /// <param name="skipped">Told why a document counts as no output; a warning on the standard error by default.</param>
    public DatabaseAiOutputs(IStateDatabase database, Action<string>? skipped = null)
    {
        this.database = database ?? throw new ArgumentNullException(nameof(database));
        this.skipped = skipped ?? StoreFiles.Warn;
    }

    /// <summary>The outputs kept for this API and provider; none when none is.</summary>
    public async ValueTask<WrittenAiOutputs> WrittenAsync(TeamSpaceId teamSpaceId, AiProvider provider, ApiIdentity api, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(teamSpaceId);
        ArgumentNullException.ThrowIfNull(provider);
        ArgumentNullException.ThrowIfNull(api);
        try
        {
            await using var connection = await database.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
            return await CurrentAsync(connection, null, teamSpaceId, provider, api, cancellationToken).ConfigureAwait(false);
        }
        catch (DbException unreadable)
        {
            // Stryker disable once String : log text; no output is the tested contract
            skipped("Cannot read the AI outputs of " + teamSpaceId.Value + " in the database: " + unreadable.GetType().Name);
            return WrittenAiOutputs.None();
        }
    }

    /// <summary>Reads the current outputs, changes them and replaces them in one transaction.</summary>
    public async ValueTask UpdateAsync(TeamSpaceId teamSpaceId, AiProvider provider, ApiIdentity api, Func<WrittenAiOutputs, WrittenAiOutputs> change, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(teamSpaceId);
        ArgumentNullException.ThrowIfNull(provider);
        ArgumentNullException.ThrowIfNull(api);
        ArgumentNullException.ThrowIfNull(change);
        await using var connection = await database.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);
        await database.HoldAsync(transaction, PostgresLockKinds.AiOutputs, teamSpaceId.Value, cancellationToken).ConfigureAwait(false);
        var current = await CurrentAsync(connection, transaction, teamSpaceId, provider, api, cancellationToken).ConfigureAwait(false);
        if (StoredAiOutputs.Next(teamSpaceId, provider, api, change(current), skipped) is not { } next)
        {
            return;
        }

        await StateCommands.ExecuteAsync(connection, transaction, Upsert, cancellationToken, Key(teamSpaceId, provider, api, ("@document", next))).ConfigureAwait(false);
        await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
    }

    private async Task<WrittenAiOutputs> CurrentAsync(DbConnection connection, DbTransaction? transaction, TeamSpaceId teamSpaceId, AiProvider provider, ApiIdentity api, CancellationToken cancellationToken)
    {
        var documents = await StateCommands.TextsAsync(connection, transaction, DocumentQuery, cancellationToken, Key(teamSpaceId, provider, api)).ConfigureAwait(false);
        return StoredAiOutputs.Read(documents.FirstOrDefault(), provider, api, skipped);
    }

    /// <summary>The parameters naming the row of that team space, provider and API version, then the others given.</summary>
    private static (string Name, object Value)[] Key(TeamSpaceId teamSpaceId, AiProvider provider, ApiIdentity api, params (string Name, object Value)[] others) =>
        [("@team", teamSpaceId.Value), ("@provider", provider.Identifier), ("@api", api.Name.Value), ("@version", api.Version.Value), .. others];
}
