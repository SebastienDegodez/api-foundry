namespace Foundry.Application.TeamSpace;

/// <summary>
/// Refusal: the claims on the APIs, or what closes them, cannot be read (A4.4). None is made nor answered meanwhile; an API is still
/// assigned directly.
/// </summary>
public sealed class ApiClaimsUnreadableException(Exception cause) : Exception(Reason, cause)
{
    /// <summary>The reason code of the refusal; the entry point picks the message.</summary>
    public const string Reason = "ApiClaimsUnreadable";
}
