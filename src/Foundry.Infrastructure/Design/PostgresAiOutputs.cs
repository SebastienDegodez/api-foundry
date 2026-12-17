using Foundry.Application.Design;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Stores;
using Npgsql;

namespace Foundry.Infrastructure.Design;

/// <summary>
/// The AI outputs of every team space in the PostgreSQL database every replica shares (E1.7, PRD §11 Scalability, PRD of the
/// portal §12, #618): one row of <c>ai_outputs</c> per team space, provider and API version, holding the very JSON document
/// the file mode writes (<see cref="FileAiOutputs"/>). A change reads the current document again and replaces it in one
/// transaction under the advisory lock of the AI outputs of its team space (design D4): two generations on two replicas
/// never lose each other's outputs, and a reader sees the former or the next document whole. Bounded, read and skipped as
/// in the other modes (<see cref="StoredAiOutputs"/>). A database that cannot be read is no output from
/// <see cref="WrittenAsync"/> and an error from <see cref="UpdateAsync"/>. A team space reads only its own documents (§11 Isolation).
/// </summary>
internal sealed class PostgresAiOutputs : IAiOutputsGateway
{
    private const string DocumentQuery =
        "SELECT document FROM ai_outputs WHERE team_space = @team AND provider = @provider AND api = @api AND version = @version";

    private const string Upsert =
        "INSERT INTO ai_outputs (team_space, provider, api, version, document) VALUES (@team, @provider, @api, @version, @document) "
        + "ON CONFLICT (team_space, provider, api, version) DO UPDATE SET document = excluded.document";

    private readonly PostgresStateDatabase database;
    private readonly Action<string> skipped;

    /// <param name="database">The database of the instance's state.</param>
    /// <param name="skipped">Told why a document counts as no output; a warning on the standard error by default.</param>
    public PostgresAiOutputs(PostgresStateDatabase database, Action<string>? skipped = null)
    {
        this.database = database ?? throw new ArgumentNullException(nameof(database));
        this.skipped = skipped ?? StoreFiles.Warn;
    }

    public async ValueTask<WrittenAiOutputs> WrittenAsync(TeamSpaceId teamSpaceId, AiProvider provider, ApiIdentity api, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(teamSpaceId);
        ArgumentNullException.ThrowIfNull(provider);
        ArgumentNullException.ThrowIfNull(api);
        try
        {
            await using var connection = await database.OpenAsync(cancellationToken).ConfigureAwait(false);
            return StoredAiOutputs.Read(await DocumentAsync(connection, null, teamSpaceId, provider, api, cancellationToken).ConfigureAwait(false), provider, api, skipped);
        }
        catch (NpgsqlException unreadable)
        {
            // Stryker disable once String : log text; no output is the tested contract
            skipped("Cannot read the AI outputs of " + teamSpaceId.Value + " in the database: " + unreadable.GetType().Name);
            return WrittenAiOutputs.None();
        }
    }

    public async ValueTask UpdateAsync(TeamSpaceId teamSpaceId, AiProvider provider, ApiIdentity api, Func<WrittenAiOutputs, WrittenAiOutputs> change, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(teamSpaceId);
        ArgumentNullException.ThrowIfNull(provider);
        ArgumentNullException.ThrowIfNull(api);
        ArgumentNullException.ThrowIfNull(change);
        await using var connection = await database.OpenAsync(cancellationToken).ConfigureAwait(false);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);
        await PostgresStateDatabase.LockAsync(transaction, PostgresLockKinds.AiOutputs, teamSpaceId.Value, cancellationToken).ConfigureAwait(false);
        var current = StoredAiOutputs.Read(await DocumentAsync(connection, transaction, teamSpaceId, provider, api, cancellationToken).ConfigureAwait(false), provider, api, skipped);
        if (StoredAiOutputs.Next(teamSpaceId, provider, api, change(current), skipped) is not { } next)
        {
            return;
        }

        await PostgresStateDatabase.ExecuteInTransactionAsync(transaction, Upsert, cancellationToken,
            ("@team", teamSpaceId.Value), ("@provider", provider.Identifier), ("@api", api.Name.Value), ("@version", api.Version.Value), ("@document", next)).ConfigureAwait(false);
        await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
    }

    private static async Task<string?> DocumentAsync(NpgsqlConnection connection, NpgsqlTransaction? transaction, TeamSpaceId teamSpaceId, AiProvider provider, ApiIdentity api, CancellationToken cancellationToken) =>
        (await PostgresStateDatabase.RowsAsync(connection, transaction, DocumentQuery, row => row.GetString(0), cancellationToken,
            ("@team", teamSpaceId.Value), ("@provider", provider.Identifier), ("@api", api.Name.Value), ("@version", api.Version.Value)).ConfigureAwait(false))
            .FirstOrDefault();
}
