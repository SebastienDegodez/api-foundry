using Foundry.Domain.Access;

namespace Foundry.Application.Shared;

/// <summary>Refusal of a call the personal token has not the permission for (A6.1), whatever the rights of its person.</summary>
public sealed class TokenPermissionMissingException(TokenAbility needed) : Exception(needed == TokenAbility.Proposal ? MayNotPropose : MayNotGenerate)
{
    public const string MayNotPropose = "TokenMayNotPropose";

    public const string MayNotGenerate = "TokenMayNotGenerate";
}
