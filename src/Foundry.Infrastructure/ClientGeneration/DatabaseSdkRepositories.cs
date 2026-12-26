using Foundry.Application.ClientGeneration;
using Foundry.Domain.ClientGeneration;
using Foundry.Infrastructure.Stores;

namespace Foundry.Infrastructure.ClientGeneration;

/// <summary>
/// The SDK repositories given to Foundry in the database of the instance's state, SQLite or PostgreSQL (EP-007, PRD of the
/// portal §12): one row of <c>sdk_repositories</c> per repository, in the order they were given, holding the very JSON line
/// the file mode appends (<see cref="FileSdkRepositories"/>). The constraints of the table keep one repository per API and
/// language, and one API and language per repository, whose column holds its name as the forges compare it: a row they refuse is decided again on what the table holds
/// (<see cref="SdkRepositories.Admits"/>), the same gift recording nothing, another one refused.
/// One given again takes the line of its row, whose <c>id</c> stays that of the first gift.
/// </summary>
internal sealed class DatabaseSdkRepositories(IStateDatabase database, Action<string>? skipped = null) : ISdkRepositoryWriterGateway
{
    private const string Insert = "INSERT INTO sdk_repositories (id, api, language, forge, repository, line) VALUES (@id, @api, @language, @forge, @repository, @line) ON CONFLICT DO NOTHING";
    private const string Again = "UPDATE sdk_repositories SET line = @line WHERE api = @api AND language = @language AND forge = @forge AND repository = @repository";
    private const string Select = "SELECT line FROM sdk_repositories ORDER BY position";

    private readonly Action<string> skipped = skipped ?? StoreFiles.Warn;

    public async Task<SdkRepositories> ReadAsync(CancellationToken cancellationToken)
    {
        await using var connection = await database.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        return SdkRepositoryLines.RepositoriesOf(await StateCommands.TextsAsync(connection, null, Select, cancellationToken).ConfigureAwait(false), skipped);
    }

    public async Task RecordAsync(SdkRepositoryId id, SdkRepository repository, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(id);
        ArgumentNullException.ThrowIfNull(repository);
        await using var connection = await database.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        var inserted = await StateCommands.ExecuteAsync(connection, null, Insert, cancellationToken,
            ("@id", id.Text), ("@api", repository.Target.Api.Value), ("@language", repository.Target.Language.Value),
            ("@forge", repository.Repository.Forge.Identifier), ("@repository", repository.Repository.Compared),
            ("@line", SdkRepositoryLines.LineOf(id, repository))).ConfigureAwait(false);
        if (inserted == 0)
        {
            var kept = SdkRepositoryLines.RepositoriesOf(await StateCommands.TextsAsync(connection, null, Select, cancellationToken).ConfigureAwait(false), skipped);
            kept.Admits(repository);
        }
    }

    public async Task GiveAgainAsync(SdkRepositoryId id, SdkRepository repository, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(id);
        ArgumentNullException.ThrowIfNull(repository);
        await using var connection = await database.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        var updated = await StateCommands.ExecuteAsync(connection, null, Again, cancellationToken,
            ("@api", repository.Target.Api.Value), ("@language", repository.Target.Language.Value),
            ("@forge", repository.Repository.Forge.Identifier), ("@repository", repository.Repository.Compared),
            ("@line", SdkRepositoryLines.LineOf(id, repository))).ConfigureAwait(false);
        if (updated == 0)
        {
            await RecordAsync(id, repository, cancellationToken).ConfigureAwait(false);
        }
    }
}
