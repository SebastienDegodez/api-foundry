using Foundry.Application.Catalogue;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Stores;

namespace Foundry.Infrastructure.Catalogue;

/// <summary>
/// The journal of the dates of the calendar in the folder the replicas share (FR-305, Q4):
/// <c>&lt;foundry.decisions.directory&gt;/.catalogue/service-ends.jsonl</c>, one line per announcement
/// (<see cref="ServiceEndLines"/>), never kept twice under one identifier (<see cref="JsonLinesFile"/>).
/// </summary>
internal sealed class FileServiceEndJournal(string directory, Action<string>? skipped = null) : IServiceEndJournalGateway, IKeptServiceEndsGateway
{
    private readonly JsonLinesFile file = new(Path.Combine(Path.GetFullPath(directory), ".catalogue", "service-ends.jsonl"));
    private readonly Action<string> skipped = skipped ?? StoreFiles.Warn;

    public async Task<ServiceEndAnnouncements> ReadAsync(ApiName api, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(api);
        return ServiceEndLines.AnnouncementsOf(await file.ReadAsync(cancellationToken), api, skipped);
    }

    public Task RecordAsync(ApiName api, AnnouncementId id, ServiceEndAnnouncement announcement, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(api);
        ArgumentNullException.ThrowIfNull(id);
        ArgumentNullException.ThrowIfNull(announcement);
        return file.AppendUnlessAsync(lines => lines.Any(line => ServiceEndLines.IdOf(line, skipped) == id.Text), ServiceEndLines.LineOf(api, id, announcement), cancellationToken);
    }
}
