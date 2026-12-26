using System.Data.Common;
using Foundry.Application.Access;
using Foundry.Domain.Access;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Stores;

namespace Foundry.Infrastructure.Access;

/// <summary>
/// The journal of the roles of the team spaces in the database of the instance's state, SQLite or PostgreSQL (A2.2): one row
/// of <c>space_role_decisions</c> per decision, in the order they were recorded, holding the very JSON line the file mode
/// appends (<see cref="FileRoleJournal"/>); a decision of an identifier already recorded is never kept twice (the unique
/// identifier refuses it), never rewritten. A role is given while no request to join a team space is answered, so that an acceptance never
/// replaces it.
/// </summary>
internal sealed class DatabaseRoleJournal(IStateDatabase database) : IRoleJournalGateway, IKeptRolesGateway
{
    private const string Insert = "INSERT INTO space_role_decisions (id, space, line) VALUES (@id, @space, @line) ON CONFLICT (id) DO NOTHING";
    private const string Select = "SELECT line FROM space_role_decisions WHERE space = @space ORDER BY position";
    private const string SelectAll = "SELECT line FROM space_role_decisions ORDER BY position";

    public async Task<SpaceRoles> ReadAsync(TeamSpaceId space, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(space);
        await using var connection = await database.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        return RoleLines.RolesOf(await StateCommands.TextsAsync(connection, null, Select, cancellationToken, ("@space", space.Value)).ConfigureAwait(false), space);
    }

    public async Task<InstanceRoles> ReadAllAsync(CancellationToken cancellationToken)
    {
        await using var connection = await database.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        return RoleLines.AllRolesOf(await LinesAsync(connection, null, cancellationToken).ConfigureAwait(false));
    }

    public async Task RecordAsync(TeamSpaceId space, RoleDecisionId id, RoleDecision decision, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(space);
        ArgumentNullException.ThrowIfNull(id);
        ArgumentNullException.ThrowIfNull(decision);
        await using var connection = await database.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);
        await database.HoldAsync(transaction, PostgresLockKinds.JoinRequests, string.Empty, cancellationToken).ConfigureAwait(false);
        await AppendAsync(transaction, id, space, decision, cancellationToken).ConfigureAwait(false);
        await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
    }

    /// <summary>Every line, read in this transaction when one is given.</summary>
    internal static async Task<IReadOnlyList<string>> LinesAsync(DbConnection connection, DbTransaction? transaction, CancellationToken cancellationToken) =>
        await StateCommands.TextsAsync(connection, transaction, SelectAll, cancellationToken).ConfigureAwait(false);

    /// <summary>Appends this decision on a role of this team space in this transaction, which holds the requests to join.</summary>
    internal static Task AppendAsync(DbTransaction transaction, RoleDecisionId id, TeamSpaceId space, RoleDecision decision, CancellationToken cancellationToken) =>
        StateCommands.ExecuteAsync(transaction.Connection!, transaction, Insert, cancellationToken, ("@id", id.Text), ("@space", space.Value), ("@line", RoleLines.LineOf(space, id, decision)));
}
