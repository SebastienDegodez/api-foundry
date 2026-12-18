using Foundry.Application.Catalogue;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Stores;

namespace Foundry.Infrastructure.Catalogue;

/// <summary>
/// The journal of the dates of the calendar in the database of the instance's state, SQLite or PostgreSQL (FR-305, Q4, PRD
/// of the portal §12): one row of <c>service_end_announcements</c> per announcement, in the order they were recorded,
/// holding the very JSON line the file mode appends (<see cref="FileServiceEndJournal"/>); an announcement of an identifier
/// already recorded is never kept twice (the unique identifier refuses it), never rewritten. A row it cannot read is skipped
/// and reported.
/// </summary>
internal sealed class DatabaseServiceEndJournal(IStateDatabase database, Action<string>? skipped = null) : IServiceEndJournalGateway, IKeptServiceEndsGateway
{
    private const string Insert = "INSERT INTO service_end_announcements (id, api, line) VALUES (@id, @api, @line) ON CONFLICT (id) DO NOTHING";
    private const string Select = "SELECT line FROM service_end_announcements WHERE api = @api ORDER BY position";

    private readonly Action<string> skipped = skipped ?? StoreFiles.Warn;

    public async Task<ServiceEndAnnouncements> ReadAsync(ApiName api, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(api);
        await using var connection = await database.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        var lines = await StateCommands.TextsAsync(connection, null, Select, cancellationToken, ("@api", api.Value)).ConfigureAwait(false);
        return ServiceEndLines.AnnouncementsOf(lines, api, skipped);
    }

    public async Task RecordAsync(ApiName api, AnnouncementId id, ServiceEndAnnouncement announcement, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(api);
        ArgumentNullException.ThrowIfNull(id);
        ArgumentNullException.ThrowIfNull(announcement);
        await using var connection = await database.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await StateCommands.ExecuteAsync(connection, null, Insert, cancellationToken,
            ("@id", id.Text), ("@api", api.Value), ("@line", ServiceEndLines.LineOf(api, id, announcement))).ConfigureAwait(false);
    }
}
