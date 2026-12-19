namespace Foundry.Domain.TeamContext;

/// <summary>A subscription a team space declares (FR-303, NFR-03): its subject and when it was declared.</summary>
public sealed record TeamSubscription(SubscriptionSubject Subject, DateTimeOffset DeclaredAt);
