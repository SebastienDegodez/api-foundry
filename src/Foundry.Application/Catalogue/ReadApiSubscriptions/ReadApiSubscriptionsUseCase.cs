using Foundry.Application.Shared;
using Foundry.Domain.Catalogue;

namespace Foundry.Application.Catalogue;

/// <summary>
/// Handles <see cref="ReadApiSubscriptionsQuery"/> (FR-303, NFR-03): beside each operation the comparisons of the API
/// change, the teams subscribed to it, by the API or by the operation, that the traffic kept for the version in force does
/// not show, dated, and the services seen whose team is subscribed (each team once, the traffic first); then the
/// subscriptions of the caller's team to the API. Reading never reads Microcks nor the forge.
/// </summary>
public sealed class ReadApiSubscriptionsUseCase(IKeptCatalogueGateway catalogue, IKeptApiOperationsGateway operations, IConsumerTeamsGateway teams, IUserAuthorization authorization)
{
    public async Task<ApiSubscriptionsViewModel> HandleAsync(ReadApiSubscriptionsQuery query, CancellationToken cancellationToken)
    {
        authorization.RequireTeamMember(query.TeamSpace);
        var kept = await SeenCatalogue.ReadAsync(catalogue, authorization, cancellationToken);
        kept.RequireOwned(query.Api);
        var changed = (kept?.Comparisons ?? VersionComparisons.None).Of(query.Api).SelectMany(comparison => comparison.ChangedOperations()).DistinctBy(operation => operation.Key);
        var consumers = await InForceConsumers.OfAsync(operations, (kept?.Entries ?? CatalogueEntries.None).Named(query.Api), cancellationToken);
        var declared = await teams.DeclaredAsync(cancellationToken);
        var subscribed = await teams.SubscribedAsync(cancellationToken);
        return new(
            [.. changed.Select(operation => OperationSubscribersViewModel.Of(operation, subscribed.Beside(query.Api, operation, consumers.CallersOf(operation.Key), declared)))],
            [.. subscribed.OfTeam(query.TeamSpace, query.Api).Select(TeamSubscriptionViewModel.Of)]);
    }
}
