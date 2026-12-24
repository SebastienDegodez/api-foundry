using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>
/// What the pass of the partner views reads of an API open to a company: the operations the last pass of the catalogue kept,
/// the reviews of its migration guides, the dates until which its versions stay served (FR-609), and the services and the
/// teams whose names no partner may read (FR-607).
/// </summary>
public interface IPartnerContentSources : IKeptApiOperationsGateway
{
    /// <summary>The reviews of its migration guides (<see cref="IKeptMigrationGuideReviewsGateway"/>).</summary>
    Task<MigrationGuideReviews> GuideReviewsOfAsync(ApiName api, CancellationToken cancellationToken);

    /// <summary>The dates its owner team announced (<see cref="IKeptServiceEndsGateway"/>).</summary>
    Task<ServiceEndAnnouncements> ServiceEndsOfAsync(ApiName api, CancellationToken cancellationToken);

    /// <summary>The services the teams declare (<see cref="IConsumerTeamsGateway.DeclaredAsync"/>).</summary>
    Task<ServiceTeams> DeclaredServicesAsync(CancellationToken cancellationToken);

    /// <summary>The subscriptions the teams declare (<see cref="IConsumerTeamsGateway.SubscribedAsync"/>).</summary>
    Task<ApiSubscriptions> SubscriptionsAsync(CancellationToken cancellationToken);
}
