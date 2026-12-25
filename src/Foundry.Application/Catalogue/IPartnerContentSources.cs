using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>
/// What is read of an API to tell what a partner company reads of it: the operations the last pass of the catalogue kept, the
/// reviews of its migration guides, the dates until which its versions stay served (FR-609), and the names of the company no
/// partner may read (FR-607).
/// </summary>
public interface IPartnerContentSources : IKeptApiOperationsGateway, IKeptConsumersGateway
{
    /// <summary>The reviews of its migration guides (<see cref="IKeptMigrationGuideReviewsGateway"/>).</summary>
    Task<MigrationGuideReviews> GuideReviewsOfAsync(ApiName api, CancellationToken cancellationToken);

    /// <summary>The dates its owner team announced (<see cref="IKeptServiceEndsGateway"/>).</summary>
    Task<ServiceEndAnnouncements> ServiceEndsOfAsync(ApiName api, CancellationToken cancellationToken);

    /// <summary>The names of the team spaces, those the administrators of the instance ever gave them included, of the services they declare and of the repositories bound to them or named in their settings; none when one of them cannot be read, which is not the same as no name.</summary>
    Task<IReadOnlyList<string>?> TeamNamesAsync(CancellationToken cancellationToken);
}
