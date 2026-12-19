using Foundry.Application.Catalogue;
using Foundry.Application.TeamSpace.Published;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.Catalogue;

/// <summary>
/// The services each team space declares, as the notices to the consumers read them (FR-303, Q1): translates Team context's
/// published <see cref="ITeamSpaceServices"/> into the catalogue's <see cref="ServiceTeams"/>.
/// </summary>
internal sealed class TeamContextConsumerTeams(ITeamSpaceServices services, ITeamSpaceSubscriptions subscriptions) : IConsumerTeamsGateway
{
    public async Task<ApiSubscriptions> SubscribedAsync(CancellationToken cancellationToken) =>
        ApiSubscriptions.Of((await subscriptions.DeclaredAsync(cancellationToken)).Select(declared =>
            new ApiSubscription(declared.TeamSpace, new SubscriptionDeclaration(new SubscriptionTarget(new ApiName(declared.Api), declared.Operation), declared.DeclaredAt))));

    public async Task<ServiceTeams> DeclaredAsync(CancellationToken cancellationToken) =>
        ServiceTeams.Of((await services.DeclaredAsync(cancellationToken)).Select(declared => new ServiceDeclaration(new ServiceName(declared.Service), declared.TeamSpace)));
}
