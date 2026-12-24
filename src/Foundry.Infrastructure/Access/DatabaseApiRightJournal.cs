using Foundry.Application.Access;
using Foundry.Domain.Access;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Stores;

namespace Foundry.Infrastructure.Access;

/// <summary>
/// The journal of the rights on single APIs in the database of the instance's state, SQLite or PostgreSQL (A2.2): one row of
/// <c>api_right_decisions</c> per decision, in the order they were recorded, holding the very JSON line the file mode appends
/// (<see cref="FileApiRightJournal"/>); a decision of an identifier already recorded is never kept twice, never rewritten.
/// </summary>
internal sealed class DatabaseApiRightJournal(IStateDatabase database) : IApiRightJournalGateway, IKeptApiRightsGateway
{
    private const string Insert = "INSERT INTO api_right_decisions (id, space, line) VALUES (@id, @space, @line) ON CONFLICT (id) DO NOTHING";
    private const string Select = "SELECT line FROM api_right_decisions WHERE space = @space ORDER BY position";
    private const string SelectAll = "SELECT line FROM api_right_decisions ORDER BY position";

    public async Task<ApiRights> ReadAsync(TeamSpaceId space, CancellationToken cancellationToken)
    {
        await using var connection = await database.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        return ApiRightLines.RightsOf(await StateCommands.TextsAsync(connection, null, Select, cancellationToken, ("@space", space.Value)).ConfigureAwait(false), space);
    }

    public async Task<IReadOnlyList<ApiRights>> ReadAllAsync(CancellationToken cancellationToken)
    {
        await using var connection = await database.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        return ApiRightLines.AllRightsOf(await StateCommands.TextsAsync(connection, null, SelectAll, cancellationToken).ConfigureAwait(false));
    }

    public async Task RecordAsync(TeamSpaceId space, RoleDecisionId id, ApiRightDecision decision, CancellationToken cancellationToken)
    {
        await using var connection = await database.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await StateCommands.ExecuteAsync(connection, null, Insert, cancellationToken,
            ("@id", id.Text), ("@space", space.Value), ("@line", ApiRightLines.LineOf(space, id, decision))).ConfigureAwait(false);
    }
}
