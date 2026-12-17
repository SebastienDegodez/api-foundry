using System.Text.Json;
using Foundry.Application.TeamSpace;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;
using Foundry.Infrastructure.Stores;

namespace Foundry.Infrastructure.TeamContext;

/// <summary>
/// The audit of first launches in the PostgreSQL database every replica shares (E5.6, PRD §11 Audit, PRD of the portal §12,
/// #618): one row of <c>team_setups</c> per first launch, holding the very JSON line the file mode appends
/// (<see cref="FileSetupJournal"/>): when, who and what, never rewritten. A row that cannot be added is an error: the first
/// launch stops before its choices are written.
/// </summary>
internal sealed class PostgresSetupJournal : ISetupJournalGateway
{
    private const string Insert = "INSERT INTO team_setups (team_space, line) VALUES (@team, @line)";

    private readonly PostgresStateDatabase database;
    private readonly TimeProvider time;

    /// <param name="database">The database of the instance's state.</param>
    /// <param name="time">The clock each first launch is stamped with.</param>
    public PostgresSetupJournal(PostgresStateDatabase database, TimeProvider? time = null)
    {
        this.database = database ?? throw new ArgumentNullException(nameof(database));
        this.time = time ?? TimeProvider.System;
    }

    public async ValueTask RecordAsync(TeamSpaceId teamSpaceId, SetupAuthor author, TeamSetup setup, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(teamSpaceId);
        ArgumentNullException.ThrowIfNull(author);
        ArgumentNullException.ThrowIfNull(setup);
        var line = JsonSerializer.Serialize(SetupLine.Of(time.GetUtcNow(), author, setup), SetupLineJson.Default.SetupLine);
        await using var connection = await database.OpenAsync(cancellationToken).ConfigureAwait(false);
        await PostgresStateDatabase.ExecuteAsync(connection, Insert, cancellationToken, ("@team", teamSpaceId.Value), ("@line", line)).ConfigureAwait(false);
    }
}
