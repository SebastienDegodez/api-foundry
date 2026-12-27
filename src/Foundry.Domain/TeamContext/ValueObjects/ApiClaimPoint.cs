namespace Foundry.Domain.TeamContext;

/// <summary>
/// Where a claim stood when a step of it was recorded: the owner of the API, and how many times the space had been archived, since
/// archiving it closes its claims for good (A2.2).
/// </summary>
public sealed record ApiClaimPoint(OwnershipPoint Owner, int Archivings);
