using System.Text.Json;
using Foundry.Application.TeamSpace;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;
using Foundry.Infrastructure.Stores;

namespace Foundry.Infrastructure.TeamContext;

/// <summary>
/// The audit of first launches in the database of the instance's state, SQLite or PostgreSQL (E5.6, PRD §11 Audit, PRD of
/// the portal §12, #617, #618): one row of <c>team_setups</c> per first launch, holding the very JSON line the file mode
/// appends (<see cref="FileSetupJournal"/>): when, who and what, never rewritten. A row that cannot be added is an error:
/// the first launch stops before its choices are written.
/// </summary>
internal sealed class DatabaseSetupJournal : ISetupJournalGateway
{
    private const string Insert = "INSERT INTO team_setups (team_space, line) VALUES (@team, @line)";

    private readonly IStateDatabase database;
    private readonly TimeProvider time;

    /// <param name="database">The database of the instance's state.</param>
    /// <param name="time">The clock each first launch is stamped with.</param>
    public DatabaseSetupJournal(IStateDatabase database, TimeProvider? time = null)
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
        await using var connection = await database.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await StateCommands.ExecuteAsync(connection, null, Insert, cancellationToken, ("@team", teamSpaceId.Value), ("@line", line)).ConfigureAwait(false);
    }
}
