namespace Foundry.Domain.Access;

/// <summary>Refusal: the administrators of the instance no longer allow this permission to the personal tokens (A6.2).</summary>
public sealed class TokenPermissionNotAllowedException() : Exception(Reason)
{
    /// <summary>The reason code of the refusal; the entry point picks the message.</summary>
    public const string Reason = "TokenPermissionNotAllowed";
}
