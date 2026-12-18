using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>Port: the reviews of the migration guides of an API the owner team recorded (FR-304), as the review and the published guides read them.</summary>
public interface IKeptMigrationGuideReviewsGateway
{
    /// <summary>The reviews of the guides of this API, in the order they were recorded; none before the first one.</summary>
    Task<MigrationGuideReviews> ReadAsync(ApiName api, CancellationToken cancellationToken);
}
