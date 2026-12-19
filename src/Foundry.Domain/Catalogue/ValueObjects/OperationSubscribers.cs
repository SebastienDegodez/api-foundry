namespace Foundry.Domain.Catalogue;

/// <summary>
/// The consumers of an operation by declaration, as the « Changements » page names them beside those seen in the traffic
/// (FR-303): the subscriptions of the teams none of whose services is seen calling it, and the services seen whose team is
/// subscribed (« vu dans le trafic · abonnée »): a team is named once, the traffic first.
/// </summary>
public sealed record OperationSubscribers(IReadOnlyList<ApiSubscription> Declared, CallingServices Subscribed);
