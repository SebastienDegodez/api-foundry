using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.Stores;

/// <summary>
/// The port <see cref="IStateSpaces"/> with a database, SQLite or PostgreSQL: the values of the column <c>team_space</c> of every
/// table that has it. A test compares this list with the schema, so that a table added later is never forgotten.
/// </summary>
internal sealed class DatabaseStateSpaces(IStateDatabase database) : IStateSpaces
{
    private const string Select =
        """
        SELECT team_space FROM proposals
        UNION SELECT team_space FROM automatic_merges
        UNION SELECT team_space FROM proposed_contracts
        UNION SELECT team_space FROM decisions
        UNION SELECT team_space FROM contract_changes
        UNION SELECT team_space FROM delivered_examples
        UNION SELECT team_space FROM opened_pull_requests
        UNION SELECT team_space FROM microcks_readings
        UNION SELECT team_space FROM replica_traffic_counts
        UNION SELECT team_space FROM summed_traffic_counts
        UNION SELECT team_space FROM divergence_decisions
        UNION SELECT team_space FROM path_decisions
        UNION SELECT team_space FROM ai_calls
        UNION SELECT team_space FROM ai_outputs
        UNION SELECT team_space FROM contract_audits
        UNION SELECT team_space FROM team_memory
        UNION SELECT team_space FROM team_setups
        UNION SELECT team_space FROM consumer_notices
        UNION SELECT team_space FROM contract_evolutions
        """;

    public async Task<IReadOnlyList<TeamSpaceId>> ReadAsync(CancellationToken cancellationToken)
    {
        await using var connection = await database.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        return [.. (await StateCommands.TextsAsync(connection, null, Select, cancellationToken).ConfigureAwait(false))
            .Where(TeamSpaceId.IsTeamSpace).Select(space => new TeamSpaceId(space))];
    }
}
