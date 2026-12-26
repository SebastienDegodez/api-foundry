using Foundry.Domain.Access;

namespace Foundry.Application.Access;

/// <summary>
/// Command: a person creates a personal token (A6.1). The entry point drew the token and only gives its fingerprint: the token itself
/// goes no further than the answer that shows it.
/// </summary>
public sealed record CreatePersonalTokenCommand(PersonalTokenId Id, TokenFingerprint Fingerprint, TypedToken Token);
