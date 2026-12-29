using Foundry.Domain.Access;

namespace Foundry.Application.Shared;

/// <summary>Refusal of a call the personal token has not the permission for (A6.1), whatever the rights of its person.</summary>
public sealed class TokenPermissionMissingException(TokenAbility needed) : Exception(ReasonOf(needed))
{
    public const string MayNotAdminister = "TokenMayNotAdminister";

    public const string MayNotPropose = "TokenMayNotPropose";

    public const string MayNotGenerate = "TokenMayNotGenerate";

    private static string ReasonOf(TokenAbility needed) => needed switch
    {
        TokenAbility.Administration => MayNotAdminister,
        TokenAbility.Proposal => MayNotPropose,
        _ => MayNotGenerate,
    };
}
