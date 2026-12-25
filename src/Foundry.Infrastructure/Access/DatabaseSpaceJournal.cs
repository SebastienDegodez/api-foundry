using Foundry.Application.Access;
using Foundry.Domain.Access;
using Foundry.Infrastructure.Stores;

namespace Foundry.Infrastructure.Access;

/// <summary>
/// The journal of the team spaces in the database of the instance's state, SQLite or PostgreSQL (A2.2): one row of
/// <c>team_space_decisions</c> per decision, in the order they were recorded, holding the very JSON line the file mode appends
/// (<see cref="FileSpaceJournal"/>), never rewritten. One decision at a time for the instance: a transaction holds the journal
/// (<see cref="IStateDatabase.HoldAsync"/>), reads it, admits the decision again, then appends it.
/// </summary>
internal sealed class DatabaseSpaceJournal(IStateDatabase database) : ISpaceJournalGateway
{
    private const string Insert = "INSERT INTO team_space_decisions (id, line) VALUES (@id, @line)";
    private const string Select = "SELECT line FROM team_space_decisions ORDER BY position";

    public async Task<SpaceRegister> ReadAsync(CancellationToken cancellationToken)
    {
        await using var connection = await database.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        return SpaceLines.RegisterOf(await StateCommands.TextsAsync(connection, null, Select, cancellationToken).ConfigureAwait(false));
    }

    public async Task RecordAsync(RoleDecisionId id, SpaceDecision decision, CancellationToken cancellationToken)
    {
        await using var connection = await database.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);
        await database.HoldAsync(transaction, PostgresLockKinds.TeamSpaces, string.Empty, cancellationToken).ConfigureAwait(false);
        if (!SpaceLines.Admit(await StateCommands.TextsAsync(connection, transaction, Select, cancellationToken).ConfigureAwait(false), id, decision))
        {
            return;
        }

        await StateCommands.ExecuteAsync(connection, transaction, Insert, cancellationToken,
            ("@id", id.Text), ("@line", SpaceLines.LineOf(id, decision))).ConfigureAwait(false);
        await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
    }
}
