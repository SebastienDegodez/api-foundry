namespace Foundry.Application.Traffic.Published;

/// <summary>Published language: one exchange of a team space and when the replica received it (FR-102, FR-103).</summary>
public sealed record ReceivedExchange(DateTimeOffset ReceivedAt, ObservedExchange Exchange);
