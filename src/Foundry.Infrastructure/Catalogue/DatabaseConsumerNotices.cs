using Foundry.Application.Catalogue;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Stores;

namespace Foundry.Infrastructure.Catalogue;

/// <summary>
/// The notices to the consumers of each team space in the database of the instance's state, SQLite or PostgreSQL (FR-303,
/// Q3, PRD of the portal §12): one row of <c>consumer_notices</c> per notice, holding the very JSON line the file mode
/// appends (<see cref="FileConsumerNotices"/>), in position order, never rewritten; the last <see cref="Most"/> notices of
/// a team space are read. A team space reads only its own rows (§11 Isolation). A row it cannot read is skipped and reported.
/// </summary>
internal sealed class DatabaseConsumerNotices(IStateDatabase database, Action<string>? skipped = null) : IConsumerNoticesGateway
{
    /// <summary>The most notices of a team space read, the last ones.</summary>
    internal const long Most = 1000;

    private const string Insert = "INSERT INTO consumer_notices (team_space, line) VALUES (@team, @line)";
    private const string Select = "SELECT line FROM (SELECT position, line FROM consumer_notices WHERE team_space = @team ORDER BY position DESC LIMIT @most) AS last ORDER BY position";

    private readonly Action<string> skipped = skipped ?? StoreFiles.Warn;

    public async Task<TeamNotices> NoticesOfAsync(TeamSpaceId teamSpace, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(teamSpace);
        await using var connection = await database.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        var lines = await StateCommands.TextsAsync(connection, null, Select, cancellationToken, ("@team", teamSpace.Value), ("@most", Most)).ConfigureAwait(false);
        return ConsumerNoticeLines.NoticesOf(teamSpace, lines, skipped);
    }

    public async Task AddAsync(TeamSpaceId teamSpace, ConsumerNotice notice, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(teamSpace);
        ArgumentNullException.ThrowIfNull(notice);
        await using var connection = await database.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await StateCommands.ExecuteAsync(connection, null, Insert, cancellationToken, ("@team", teamSpace.Value), ("@line", ConsumerNoticeLines.LineOf(notice))).ConfigureAwait(false);
    }
}
