using System.Text.Json;
using Dapper;
using Foundry.Application.FirstLaunch;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;
using Foundry.Infrastructure.Stores;

namespace Foundry.Infrastructure.TeamContext;

/// <summary>
/// The audit of first launches in the SQLite database of the instance (E5.6, PRD §11 Audit, PRD of the portal §12): one
/// row of <c>team_setups</c> per first launch, holding the very JSON line the file mode appends
/// (<see cref="FileSetupJournal"/>): when, who and what, never rewritten. A row that cannot be added is an error: the
/// first launch stops before its choices are written.
/// </summary>
public sealed class SqliteSetupJournal : ISetupJournalGateway
{
    private readonly SqliteStateDatabase database;
    private readonly TimeProvider time;

    /// <param name="database">The database of the instance's state.</param>
    /// <param name="time">The clock each first launch is stamped with.</param>
    public SqliteSetupJournal(SqliteStateDatabase database, TimeProvider? time = null)
    {
        this.database = database ?? throw new ArgumentNullException(nameof(database));
        this.time = time ?? TimeProvider.System;
    }

    public void Record(TeamSpaceId teamSpaceId, SetupAuthor author, TeamSetup setup)
    {
        ArgumentNullException.ThrowIfNull(teamSpaceId);
        ArgumentNullException.ThrowIfNull(author);
        ArgumentNullException.ThrowIfNull(setup);
        // Typed: Dapper.AOT does not see the JSON source generator's types, and would leave an untyped value to reflection.
        string line = JsonSerializer.Serialize(SetupLine.Of(time.GetUtcNow(), author, setup), SetupLineJson.Default.SetupLine);
        using var connection = database.Open();
        connection.Execute("INSERT INTO team_setups (team_space, line) VALUES (@team, @line)", new { team = teamSpaceId.Value, line });
    }
}
