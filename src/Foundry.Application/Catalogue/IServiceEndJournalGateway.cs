using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>
/// Port of <c>AnnounceServiceEndUseCase</c> (FR-305, Q4): the journal of the dates of the calendar, read to know the date in
/// force, and appended, never rewritten; an announcement of an identifier already recorded is never kept twice.
/// </summary>
public interface IServiceEndJournalGateway : IKeptServiceEndsGateway
{
    /// <summary>Records this announcement of a date of this API under its identifier.</summary>
    Task RecordAsync(ApiName api, AnnouncementId id, ServiceEndAnnouncement announcement, CancellationToken cancellationToken);
}
