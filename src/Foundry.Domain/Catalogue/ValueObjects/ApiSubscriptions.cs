using System.Collections;
using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Catalogue;

/// <summary>The subscriptions every team space declares, first-class collection (FR-303).</summary>
public sealed class ApiSubscriptions : IEnumerable<ApiSubscription>
{
    private readonly IReadOnlyList<ApiSubscription> subscriptions;

    private ApiSubscriptions(IEnumerable<ApiSubscription> subscriptions)
    {
        this.subscriptions = [.. subscriptions];
    }

    public static ApiSubscriptions None { get; } = new([]);

    public static ApiSubscriptions Of(IEnumerable<ApiSubscription> subscriptions) => new(subscriptions);

    /// <summary>The team spaces subscribed to this operation of this API, by the API or by the operation, each once, by name.</summary>
    public IReadOnlyList<TeamSpaceId> TeamsCovering(ApiName api, OperationName operation) =>
        [.. Covering(api, operation).Select(subscription => subscription.Team)];

    /// <summary>
    /// The consumers by declaration of this operation, beside the services seen calling it: each team once, the traffic
    /// first. A team one of whose declared services is seen is told by that service, marked subscribed; another is named
    /// with the earliest of its declarations that cover the operation.
    /// </summary>
    public OperationSubscribers Beside(ApiName api, OperationName operation, CallingServices seen, ServiceTeams teams)
    {
        var covering = Covering(api, operation);
        var subscribed = covering.Select(subscription => subscription.Team).ToHashSet();
        var shownBySeen = seen.TeamsAmong(teams).ToHashSet();
        return new(
            [.. covering.Where(subscription => !shownBySeen.Contains(subscription.Team))],
            CallingServices.Of(seen.Where(service => teams.TeamsDeclaring(service).Any(subscribed.Contains))));
    }

    /// <summary>The team spaces subscribed to this API, by the API or one of its operations, each once, by name (FR-305, Q1).</summary>
    public IEnumerable<TeamSpaceId> TeamsSubscribedTo(ApiName api) =>
        subscriptions.Where(subscription => subscription.Declaration.IsTo(api)).Select(subscription => subscription.Team).Distinct().OrderBy(team => team.Value, StringComparer.Ordinal);

    /// <summary>The subscriptions of this team space to this API, in the order they were declared.</summary>
    public IReadOnlyList<ApiSubscription> OfTeam(TeamSpaceId team, ApiName api) => [.. subscriptions.Where(subscription => subscription.IsOf(team, api))];

    /// <summary>The earliest subscription of each team space that covers this operation, by the name of the team.</summary>
    private IReadOnlyList<ApiSubscription> Covering(ApiName api, OperationName operation) =>
        [.. subscriptions.Where(subscription => subscription.Covers(api, operation))
            .GroupBy(subscription => subscription.Team)
            .Select(team => team.MinBy(subscription => subscription.DeclaredAt())!)
            .OrderBy(subscription => subscription.Team.Value, StringComparer.Ordinal)];

    public IEnumerator<ApiSubscription> GetEnumerator() => subscriptions.GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}
