using Foundry.Domain.Access;
using Foundry.Infrastructure.Stores;

namespace Foundry.Infrastructure.Access;

/// <summary>
/// The calls of the agents in the database of the instance's state, SQLite or PostgreSQL (A6.11): one row of <c>agent_calls</c> each, holding the very JSON
/// line the file mode appends (<see cref="FileAgentCallLines"/>), and its day as a number. Two replicas that write at once may pass the most of a day by a row or two.
/// </summary>
internal sealed class DatabaseAgentCallLines(IStateDatabase database) : IAgentCallLines
{
    private const string Kept = "FROM agent_calls WHERE agent = @agent AND day >= @oldest";
    private const string Count = "SELECT COUNT(*) " + Kept;
    private const string Select = "SELECT line " + Kept + " ORDER BY day DESC, position DESC LIMIT @most OFFSET @before";
    private const string CountOfDay = "SELECT COUNT(*) FROM agent_calls WHERE agent = @agent AND day = @day";
    private const string Insert = "INSERT INTO agent_calls (agent, day, line) VALUES (@agent, @day, @line)";
    private const string Forget = "DELETE FROM agent_calls WHERE day < @oldest";

    public async Task<bool> AppendAsync(TokenFingerprint agent, DateOnly day, string line, CancellationToken cancellationToken)
    {
        await using var connection = await database.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        if (await StateCommands.NumberAsync(connection, null, CountOfDay, cancellationToken, ("@agent", agent.Value), ("@day", (long)day.DayNumber)).ConfigureAwait(false) >= AgentHistory.MostADay)
        {
            return false;
        }

        await StateCommands.ExecuteAsync(connection, null, Insert, cancellationToken, ("@agent", agent.Value), ("@day", (long)day.DayNumber), ("@line", line)).ConfigureAwait(false);
        return true;
    }

    public async Task ForgetAsync(DateOnly oldest, CancellationToken cancellationToken)
    {
        await using var connection = await database.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await StateCommands.ExecuteAsync(connection, null, Forget, cancellationToken, ("@oldest", (long)oldest.DayNumber)).ConfigureAwait(false);
    }

    public async Task<(IReadOnlyList<string> Lines, int Total)> ReadAsync(TokenFingerprint agent, DateOnly oldest, int before, int most, CancellationToken cancellationToken)
    {
        await using var connection = await database.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        var total = await StateCommands.NumberAsync(connection, null, Count, cancellationToken, ("@agent", agent.Value), ("@oldest", (long)oldest.DayNumber)).ConfigureAwait(false);
        var lines = await StateCommands.TextsAsync(connection, null, Select, cancellationToken,
            ("@agent", agent.Value), ("@oldest", (long)oldest.DayNumber), ("@most", (long)most), ("@before", (long)before)).ConfigureAwait(false);
        return (lines, (int)total);
    }
}
