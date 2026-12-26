namespace Foundry.Domain.Access;

/// <summary>What finds a personal token: its identifier in a list, its fingerprint at a call.</summary>
public sealed record TokenKey(PersonalTokenId Id, TokenFingerprint Fingerprint);
