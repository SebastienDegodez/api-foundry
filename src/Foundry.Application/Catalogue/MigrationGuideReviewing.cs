using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>
/// The guide a review decides on (FR-304): proposed now and reviewable by the caller, else refused with
/// <see cref="MigrationGuideNotFoundException"/>; never reviewed before, else refused with
/// <see cref="MigrationGuideAlreadyReviewedException"/>: a review is final. Takes its ports as arguments.
/// </summary>
internal static class MigrationGuideReviewing
{
    internal static async Task<MigrationGuide> UnreviewedAsync(
        ProposedGuides proposed, IKeptMigrationGuideReviewsGateway journal, ApiName api, MigrationGuideId id, CancellationToken cancellationToken)
    {
        var guide = proposed.Reviewable(id) ?? throw new MigrationGuideNotFoundException(api, id.Text);
        return (await journal.ReadAsync(api, cancellationToken)).Of(id) is null
            ? guide
            : throw new MigrationGuideAlreadyReviewedException(api, id.Text);
    }
}
