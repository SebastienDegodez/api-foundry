namespace Foundry.Domain.TeamContext;

/// <summary>One entry of the journal of the claims on the APIs (A4.4). Appended, never rewritten.</summary>
public sealed record ApiClaimEntry(ApiClaimChange Change, ApiClaimMoment Moment);
