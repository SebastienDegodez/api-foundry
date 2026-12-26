namespace Foundry.Domain.TeamContext;

/// <summary>What a team space reads of its last claim on an API: how it stands, and who made the step that tells it, and when.</summary>
public sealed record ApiClaimReading(ApiClaimId Id, ApiClaimStanding Standing);
