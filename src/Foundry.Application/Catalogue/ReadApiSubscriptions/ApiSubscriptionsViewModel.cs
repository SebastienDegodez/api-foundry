using Foundry.Domain.Catalogue;

namespace Foundry.Application.Catalogue;

/// <summary>
/// Read model of the subscriptions of an API (FR-303, NFR-03): beside each operation its comparisons change, the consumers
/// by declaration, and the subscriptions of the caller's team to it, for « Déclarer un abonnement » and « Retirer
/// l'abonnement ».
/// </summary>
public sealed record ApiSubscriptionsViewModel(IReadOnlyList<OperationSubscribersViewModel> Operations, IReadOnlyList<TeamSubscriptionViewModel> Mine);

/// <summary>
/// The consumers by declaration of one operation, by its verb and path: the teams subscribed none of whose services is
/// seen calling it, « checkout-team · déclarée le 2026-12-10 », by name; and the services seen whose team is subscribed,
/// « vu dans le trafic · abonnée »: a team named once, the traffic first.
/// </summary>
public sealed record OperationSubscribersViewModel(string Key, IReadOnlyList<DeclaredConsumerViewModel> Declared, IReadOnlyList<string> Subscribed)
{
    /// <summary>The consumers by declaration of this operation, the services by name.</summary>
    public static OperationSubscribersViewModel Of(OperationName operation, OperationSubscribers subscribers) =>
        new(operation.Key.Value,
            [.. subscribers.Declared.Select(subscription => new DeclaredConsumerViewModel(subscription.Team.Value, subscription.DeclaredAt()))],
            [.. subscribers.Subscribed.Select(service => service.Text).Order(StringComparer.Ordinal)]);
}

/// <summary>A team subscribed by declaration and when it declared it.</summary>
public sealed record DeclaredConsumerViewModel(string Team, DateTimeOffset DeclaredAt);

/// <summary>A subscription of the caller's team: the operation it covers alone, none for the whole API, and when it was declared.</summary>
public sealed record TeamSubscriptionViewModel(string? Operation, DateTimeOffset DeclaredAt)
{
    /// <summary>The subscription as the page offers to withdraw it.</summary>
    public static TeamSubscriptionViewModel Of(ApiSubscription subscription) => new(subscription.Declaration.Target.Operation, subscription.DeclaredAt());
}
