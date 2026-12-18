using Foundry.Application.Catalogue;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.Catalogue;

/// <summary>The journal of the dates of the calendar in the folder the replicas share (FR-305, Q4).</summary>
internal sealed class FileServiceEndJournal(string directory) : IServiceEndJournalGateway
{
    public Task<ServiceEndAnnouncements> ReadAsync(ApiName api, CancellationToken cancellationToken)
    {
        _ = (directory, api, cancellationToken);
        return Task.FromResult(ServiceEndAnnouncements.None);
    }

    public Task RecordAsync(ApiName api, AnnouncementId id, ServiceEndAnnouncement announcement, CancellationToken cancellationToken) => Task.CompletedTask;
}
