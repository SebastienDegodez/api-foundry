using Foundry.Application.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Stores;

namespace Foundry.Infrastructure.Proposal;

/// <summary>
/// The pull requests each team space opened, in the database of the instance's state, SQLite or PostgreSQL (#1207): one row of
/// <c>opened_pull_requests</c> each, holding the very JSON document the file mode writes (<see cref="FileOpenedPullRequests"/>).
/// </summary>
internal sealed class DatabaseOpenedPullRequests(IStateDatabase database) : IOpenedPullRequestsGateway
{
    private const string Upsert =
        "INSERT INTO opened_pull_requests (team_space, id, document) VALUES (@team, @id, @document) ON CONFLICT (team_space, id) DO UPDATE SET document = excluded.document";
    private const string Select = "SELECT document FROM opened_pull_requests WHERE team_space = @team AND id = @id";

    public async Task RememberAsync(TeamSpaceId teamSpaceId, TeamPullRequest opened, CancellationToken cancellationToken)
    {
        await using var connection = await database.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await StateCommands.ExecuteAsync(connection, null, Upsert, cancellationToken, ("@team", teamSpaceId.Value),
            ("@id", PullRequestId.Of(opened.Location.Address()).Value), ("@document", StoredTeamPullRequest.TextOf(opened))).ConfigureAwait(false);
    }

    public async Task<TeamPullRequest?> FindAsync(TeamSpaceId teamSpaceId, PullRequestId id, CancellationToken cancellationToken)
    {
        await using var connection = await database.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        var documents = await StateCommands.TextsAsync(connection, null, Select, cancellationToken, ("@team", teamSpaceId.Value), ("@id", id.Value)).ConfigureAwait(false);
        return documents.Select(StoredTeamPullRequest.Read).SingleOrDefault();
    }
}
