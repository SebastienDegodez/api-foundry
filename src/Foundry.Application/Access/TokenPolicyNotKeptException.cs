namespace Foundry.Application.Access;

/// <summary>
/// Refusal: what an administrator decided for the personal tokens could not be written (A6.2). Nothing changed: the tokens they meant to stop
/// still serve, which <see cref="PersonalTokensUnreadableException"/> would deny.
/// </summary>
public sealed class TokenPolicyNotKeptException(Exception cause) : Exception(Reason, cause)
{
    /// <summary>The reason code of the refusal; the entry point picks the message.</summary>
    public const string Reason = "TokenPolicyNotKept";
}
