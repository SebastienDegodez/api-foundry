using Foundry.Application.Catalogue;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Catalogue;
using Foundry.UnitTest.Catalogue;
using Foundry.UnitTest.MigrationGuides;

namespace Foundry.UnitTest.PartnerChanges;

/// <summary>What the pass of the partner views reads in a test: these operations through the real adapter, and no guide, no end of service nor declaration but those given.</summary>
internal static class PartnerContentOf
{
    internal static IPartnerContentSources Nothing => Of(new NoKeptOperations());

    internal static IPartnerContentSources Of(
        IKeptApiOperationsGateway operations, IKeptMigrationGuideReviewsGateway? reviews = null, IKeptServiceEndsGateway? ends = null, IConsumerTeamsGateway? teams = null) =>
        new PartnerContentSources(operations, reviews ?? new KeptReviews(), ends ?? new NoServiceEnds(), teams ?? new DeclaredTeams(ServiceTeams.None, ApiSubscriptions.None));

    private sealed class NoServiceEnds : IKeptServiceEndsGateway
    {
        public Task<ServiceEndAnnouncements> ReadAsync(ApiName api, CancellationToken cancellationToken) => Task.FromResult(ServiceEndAnnouncements.None);
    }
}

/// <summary>What the teams declare: their services and their subscriptions.</summary>
internal sealed class DeclaredTeams(ServiceTeams services, ApiSubscriptions subscriptions) : IConsumerTeamsGateway
{
    public Task<ServiceTeams> DeclaredAsync(CancellationToken cancellationToken) => Task.FromResult(services);

    public Task<ApiSubscriptions> SubscribedAsync(CancellationToken cancellationToken) => Task.FromResult(subscriptions);
}
