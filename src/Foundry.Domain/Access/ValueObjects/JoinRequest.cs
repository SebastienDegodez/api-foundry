namespace Foundry.Domain.Access;

/// <summary>A request to join a team space (A2.10).</summary>
public sealed record JoinRequest(JoinRequestId Id, JoinWish Wish);
