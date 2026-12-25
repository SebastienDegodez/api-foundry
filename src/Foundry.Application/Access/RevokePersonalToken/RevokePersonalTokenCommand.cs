using Foundry.Domain.Access;

namespace Foundry.Application.Access;

/// <summary>Command: the person signed in revokes this personal token, theirs or one they administer (A6.4).</summary>
public sealed record RevokePersonalTokenCommand(PersonalTokenId Token);
