using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>
/// Port of <c>AcceptMigrationGuideUseCase</c> and <c>RejectMigrationGuideUseCase</c> (FR-304): the journal of the reviews of
/// the migration guides, read to refuse a second review, and appended, never rewritten.
/// </summary>
public interface IMigrationGuideJournalGateway : IKeptMigrationGuideReviewsGateway
{
    /// <summary>Records the review of a guide of this API; a second review of the same guide is never kept.</summary>
    Task RecordAsync(ApiName api, MigrationGuideReview review, CancellationToken cancellationToken);
}
