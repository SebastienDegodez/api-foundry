using Foundry.Domain.SharedKernel;

namespace Foundry.Application.TeamSpace.Published;

/// <summary>
/// A subscription a team space declares (FR-303, NFR-03), published: the API, the operation when it covers that one alone,
/// and when it was declared; names and a date only.
/// </summary>
public sealed record DeclaredSubscription(TeamSpaceId TeamSpace, string Api, string? Operation, DateTimeOffset DeclaredAt);
