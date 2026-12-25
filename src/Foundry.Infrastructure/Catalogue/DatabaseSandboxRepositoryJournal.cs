using Foundry.Application.Catalogue;
using Foundry.Domain.Catalogue;
using Foundry.Infrastructure.Stores;

namespace Foundry.Infrastructure.Catalogue;

/// <summary>
/// The journal of the declarations of the sandbox repository in the database of the instance's state, SQLite or PostgreSQL
/// (FR-604): one row of <c>sandbox_repositories</c> per declaration, in the order they were recorded, holding the very JSON line
/// the file mode appends (<see cref="FileSandboxRepositoryJournal"/>), the last one in force.
/// </summary>
internal sealed class DatabaseSandboxRepositoryJournal(IStateDatabase database) : ISandboxRepositoryJournalGateway
{
    private const string Insert = "INSERT INTO sandbox_repositories (id, line) VALUES (@id, @line) ON CONFLICT (id) DO NOTHING";
    private const string SelectLast = "SELECT line FROM sandbox_repositories ORDER BY position DESC LIMIT 1";

    public async Task<SandboxRepository?> CurrentAsync(CancellationToken cancellationToken)
    {
        await using var connection = await database.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        return SandboxRepositoryLines.CurrentOf(await StateCommands.TextsAsync(connection, null, SelectLast, cancellationToken).ConfigureAwait(false));
    }

    public async Task RecordAsync(SandboxDeclarationId id, SandboxRepository repository, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(id);
        ArgumentNullException.ThrowIfNull(repository);
        await using var connection = await database.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await StateCommands.ExecuteAsync(connection, null, Insert, cancellationToken, ("@id", id.Text), ("@line", SandboxRepositoryLines.LineOf(id, repository))).ConfigureAwait(false);
    }
}
